using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KisiselFinansApp.Data;
using KisiselFinansApp.Data.Depolar;
using KisiselFinansApp.Models;
using KisiselFinansApp.Models.Raporlar;
using Microsoft.EntityFrameworkCore;

namespace KisiselFinansApp.Services
{
    /// <summary>
    /// <see cref="IFinansServisi"/>'nin SQLite + Entity Framework Core uygulaması.
    /// Her işlem kısa ömürlü bir <see cref="FinansDbContext"/> açar ve kapatır.
    /// </summary>
    public sealed class FinansServisi : IFinansServisi
    {
        private readonly Func<FinansDbContext> _baglamFabrikasi;

        public FinansServisi() : this(() => new FinansDbContext())
        {
        }

        public FinansServisi(Func<FinansDbContext> baglamFabrikasi)
        {
            _baglamFabrikasi = baglamFabrikasi ?? throw new ArgumentNullException(nameof(baglamFabrikasi));
        }

        public void VeritabaniniHazirla()
        {
            try
            {
                using var db = _baglamFabrikasi();
                db.Database.Migrate();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Veritabanı hazırlanamadı: {ex.Message}", ex);
            }
        }

        #region Kategori ve hesap

        public List<Kategori> KategorileriGetir(string? tur = null)
        {
            using var db = _baglamFabrikasi();
            var sorgu = db.Kategoriler.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(tur))
                sorgu = sorgu.Where(k => k.Tur == tur);
            return sorgu.OrderBy(k => k.Ad).ToList();
        }

        public Kategori KategoriEkle(string ad, string tur)
        {
            using var db = _baglamFabrikasi();
            var depo = new Depo<Kategori>(db);
            string temizAd = (ad ?? string.Empty).Trim();

            if (depo.VarMi(k => k.Ad == temizAd && k.Tur == tur))
                throw new InvalidOperationException($"'{temizAd}' adında bir {tur.ToLowerInvariant()} kategorisi zaten var.");

            var kategori = new Kategori { Ad = temizAd, Tur = tur };
            depo.Ekle(kategori);
            db.SaveChanges();
            return kategori;
        }

        public List<HesapOzeti> HesaplariGetir()
        {
            using var db = _baglamFabrikasi();
            var hesaplar = db.Hesaplar.AsNoTracking().OrderBy(h => h.Id).ToList();

            // SQLite decimal toplamayı SQL tarafında desteklemediği için toplama bellekte yapılır.
            var etkiler = db.Islemler.AsNoTracking()
                .Select(i => new { i.HesapId, i.Tur, i.Tutar })
                .AsEnumerable()
                .GroupBy(i => i.HesapId)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Tur == IslemTuru.Gelir ? i.Tutar : -i.Tutar));

            return hesaplar
                .Select(h => new HesapOzeti(h.Id, h.Ad, h.AcilisBakiyesi,
                    h.AcilisBakiyesi + etkiler.GetValueOrDefault(h.Id), h.Banka, h.Tip, h.KartLimiti))
                .ToList();
        }

        public Hesap HesapGetir(int id)
        {
            using var db = _baglamFabrikasi();
            return new Depo<Hesap>(db).Getir(id);
        }

        /// <summary>Id'si 0 olan hesabı ekler, diğerlerini günceller.</summary>
        public void HesapKaydet(Hesap hesap)
        {
            ArgumentNullException.ThrowIfNull(hesap);
            using var db = _baglamFabrikasi();
            var depo = new Depo<Hesap>(db);
            string ad = (hesap.Ad ?? string.Empty).Trim();

            if (depo.VarMi(h => h.Ad == ad && h.Id != hesap.Id))
                throw new InvalidOperationException($"'{ad}' adında bir kart/hesap zaten var. Ayırt edici bir ad girin (ör. banka adıyla).");

            var kayit = hesap.Id == 0 ? new Hesap() : depo.Getir(hesap.Id);
            kayit.Ad = ad;
            kayit.Banka = (hesap.Banka ?? string.Empty).Trim();
            kayit.Tip = hesap.Tip;
            kayit.AcilisBakiyesi = hesap.AcilisBakiyesi;
            kayit.KartLimiti = hesap.Tip == HesapTipi.KrediKarti ? hesap.KartLimiti : 0m;
            if (hesap.Id == 0) depo.Ekle(kayit);
            db.SaveChanges();
        }

        public void HesapSil(int id)
        {
            using var db = _baglamFabrikasi();
            if (db.Islemler.Any(i => i.HesapId == id) || db.TekrarlayanIslemler.Any(t => t.HesapId == id))
                throw new InvalidOperationException("Bu karta bağlı işlem veya sabit işlem var; silinemez.");
            var depo = new Depo<Hesap>(db);
            depo.Sil(depo.Getir(id));
            db.SaveChanges();
        }

        #endregion

        #region İşlemler

        public List<IslemSatiri> IslemleriGetir(DateTime? baslangic = null, DateTime? bitis = null, int? hesapId = null)
        {
            using var db = _baglamFabrikasi();
            var sorgu = db.Islemler.AsNoTracking().Include(i => i.Kategori).Include(i => i.Hesap).AsQueryable();

            if (baslangic.HasValue) sorgu = sorgu.Where(i => i.Tarih >= baslangic.Value.Date);
            if (bitis.HasValue)
            {
                var son = bitis.Value.Date.AddDays(1);
                sorgu = sorgu.Where(i => i.Tarih < son);
            }
            if (hesapId.HasValue) sorgu = sorgu.Where(i => i.HesapId == hesapId.Value);

            return sorgu
                .OrderByDescending(i => i.Tarih).ThenByDescending(i => i.Id)
                .AsEnumerable()
                .Select(SatiraDonustur)
                .ToList();
        }

        public Islem IslemGetir(int id)
        {
            using var db = _baglamFabrikasi();
            return db.Islemler.AsNoTracking().FirstOrDefault(i => i.Id == id)
                   ?? throw new KeyNotFoundException($"#{id} numaralı işlem bulunamadı.");
        }

        public Islem? SonIslemiGetir()
        {
            using var db = _baglamFabrikasi();
            return db.Islemler.AsNoTracking().OrderByDescending(i => i.Id).FirstOrDefault();
        }

        public int IslemEkle(Islem islem)
        {
            ArgumentNullException.ThrowIfNull(islem);
            using var db = _baglamFabrikasi();
            IliskileriDogrula(db, islem.HesapId, islem.KategoriId, islem.Tur);

            islem.Id = 0;
            islem.Aciklama = (islem.Aciklama ?? string.Empty).Trim();
            new Depo<Islem>(db).Ekle(islem);
            db.SaveChanges();
            return islem.Id;
        }

        public void IslemGuncelle(Islem guncel)
        {
            ArgumentNullException.ThrowIfNull(guncel);
            using var db = _baglamFabrikasi();
            var mevcut = new Depo<Islem>(db).Getir(guncel.Id);
            IliskileriDogrula(db, guncel.HesapId, guncel.KategoriId, guncel.Tur);

            mevcut.Tur = guncel.Tur;
            mevcut.HesapId = guncel.HesapId;
            mevcut.KategoriId = guncel.KategoriId;
            mevcut.Tutar = guncel.Tutar;
            mevcut.Tarih = guncel.Tarih;
            mevcut.OdemeYontemi = guncel.OdemeYontemi;
            mevcut.TaksitSayisi = guncel.TaksitSayisi;
            mevcut.Aciklama = (guncel.Aciklama ?? string.Empty).Trim();
            db.SaveChanges();
        }

        public void IslemSil(int id)
        {
            using var db = _baglamFabrikasi();
            var depo = new Depo<Islem>(db);
            depo.Sil(depo.Getir(id));
            db.SaveChanges();
        }

        private static void IliskileriDogrula(FinansDbContext db, int hesapId, int kategoriId, string tur)
        {
            if (hesapId > 0 && !db.Hesaplar.Any(h => h.Id == hesapId))
                throw new InvalidOperationException("Seçilen hesap bulunamadı.");

            if (kategoriId > 0)
            {
                var kategori = db.Kategoriler.AsNoTracking().FirstOrDefault(k => k.Id == kategoriId)
                               ?? throw new InvalidOperationException("Seçilen kategori bulunamadı.");
                if (kategori.Tur != tur)
                    throw new InvalidOperationException($"'{kategori.Ad}' bir {kategori.Tur.ToLowerInvariant()} kategorisi; {tur.ToLowerInvariant()} işleminde kullanılamaz.");
            }
        }

        private static IslemSatiri SatiraDonustur(Islem i) => new(
            i.Id, i.Tarih, i.Tur,
            i.KategoriId, i.Kategori?.Ad ?? "?",
            i.HesapId, i.Hesap?.Ad ?? "?",
            i.OdemeYontemi, i.Tutar, i.TaksitSayisi, i.Aciklama);

        #endregion

        #region Bütçe limiti

        public void LimitKaydet(int kategoriId, int ay, int yil, decimal aylikLimit)
        {
            using var db = _baglamFabrikasi();
            var kategori = db.Kategoriler.Find(kategoriId)
                           ?? throw new InvalidOperationException("Limit için geçerli bir kategori seçin.");
            if (kategori.Tur != IslemTuru.Gider)
                throw new InvalidOperationException("Bütçe limiti yalnızca gider kategorilerine tanımlanabilir.");

            var mevcut = db.ButceHedefleri.FirstOrDefault(b => b.KategoriId == kategoriId && b.Ay == ay && b.Yil == yil);
            if (mevcut == null)
                db.ButceHedefleri.Add(new ButceHedefi { KategoriId = kategoriId, Ay = ay, Yil = yil, AylikLimit = aylikLimit });
            else
                mevcut.AylikLimit = aylikLimit;

            db.SaveChanges();
        }

        #endregion

        #region Sabit (tekrarlayan) işlemler

        public List<SabitSatiri> SabitleriGetir()
        {
            using var db = _baglamFabrikasi();
            return db.TekrarlayanIslemler.AsNoTracking()
                .Include(t => t.Kategori).Include(t => t.Hesap)
                .OrderBy(t => t.AyinGunu)
                .AsEnumerable()
                .Select(t => new SabitSatiri(t.Id, t.Baslik, t.Tur, t.Kategori?.Ad ?? "?", t.Hesap?.Ad ?? "?",
                    t.Tutar, t.AyinGunu, t.AktifMi))
                .ToList();
        }

        public void SabitEkle(TekrarlayanIslem sabit)
        {
            ArgumentNullException.ThrowIfNull(sabit);
            using var db = _baglamFabrikasi();
            IliskileriDogrula(db, sabit.HesapId, sabit.KategoriId, sabit.Tur);
            sabit.Id = 0;
            sabit.Baslik = (sabit.Baslik ?? string.Empty).Trim();
            new Depo<TekrarlayanIslem>(db).Ekle(sabit);
            db.SaveChanges();
        }

        /// <summary>Aktif sabit işlemlerden seçili ay için henüz oluşturulmamış olanları işlem olarak ekler.</summary>
        public int TekrarlayanlariOlustur(int ay, int yil)
        {
            using var db = _baglamFabrikasi();
            var bas = new DateTime(yil, ay, 1);
            var bit = bas.AddMonths(1);

            var zatenOlusanlar = db.Islemler
                .Where(i => i.TekrarlayanIslemId != null && i.Tarih >= bas && i.Tarih < bit)
                .Select(i => i.TekrarlayanIslemId!.Value)
                .ToHashSet();

            var yeniIslemler = db.TekrarlayanIslemler
                .Where(t => t.AktifMi)
                .AsEnumerable()
                .Where(t => !zatenOlusanlar.Contains(t.Id))
                .Select(t => t.IslemOlustur(ay, yil))
                .ToList();

            db.Islemler.AddRange(yeniIslemler);
            db.SaveChanges();
            return yeniIslemler.Count;
        }

        #endregion

        #region Kumbaralar

        public List<BirikimKumbarasi> KumbaralariGetir()
        {
            using var db = _baglamFabrikasi();
            return db.Kumbaralar.AsNoTracking().OrderBy(k => k.Ad).ToList();
        }

        public void KumbaraEkleVeyaParaEkle(string ad, decimal hedefTutar, decimal eklenecekTutar)
        {
            using var db = _baglamFabrikasi();
            string temizAd = (ad ?? string.Empty).Trim();
            var mevcut = db.Kumbaralar.FirstOrDefault(k => k.Ad == temizAd);

            if (mevcut == null)
            {
                var yeni = new BirikimKumbarasi { Ad = temizAd, HedefTutar = hedefTutar };
                yeni.ParaEkle(eklenecekTutar);
                db.Kumbaralar.Add(yeni);
            }
            else
            {
                if (hedefTutar > 0) mevcut.HedefTutar = hedefTutar;
                mevcut.ParaEkle(eklenecekTutar);
            }

            db.SaveChanges();
        }

        #endregion

        #region JSON içe aktarma

        /// <summary>
        /// <see cref="RaporServisi.JsonDisaAktar"/> ile alınmış yedeği ekler.
        /// Kategori/hesap adları eşleşmezse ilgili kayıt oluşturulur. Tümü tek bir işlemde (transaction) eklenir.
        /// </summary>
        public int JsonIceAktar(string dosyaYolu)
        {
            if (!File.Exists(dosyaYolu))
                throw new FileNotFoundException("Seçilen dosya bulunamadı.", dosyaYolu);

            List<IslemSatiri>? gelen;
            try
            {
                gelen = JsonSerializer.Deserialize<List<IslemSatiri>>(File.ReadAllText(dosyaYolu, Encoding.UTF8));
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("Dosya geçerli bir finans yedeği değil.", ex);
            }

            if (gelen == null || gelen.Count == 0) return 0;

            using var db = _baglamFabrikasi();
            using var transaction = db.Database.BeginTransaction();

            var kategoriler = db.Kategoriler.ToList();
            var hesaplar = db.Hesaplar.ToList();

            foreach (var s in gelen)
            {
                var kategori = kategoriler.FirstOrDefault(k => k.Ad == s.Kategori && k.Tur == s.Tur);
                if (kategori == null)
                {
                    kategori = new Kategori { Ad = s.Kategori, Tur = s.Tur };
                    db.Kategoriler.Add(kategori);
                    kategoriler.Add(kategori);
                }

                var hesap = hesaplar.FirstOrDefault(h => h.Ad == s.Hesap);
                if (hesap == null)
                {
                    hesap = new Hesap { Ad = s.Hesap };
                    db.Hesaplar.Add(hesap);
                    hesaplar.Add(hesap);
                }

                db.Islemler.Add(new Islem
                {
                    Tur = s.Tur,
                    Kategori = kategori,
                    Hesap = hesap,
                    Tutar = s.Tutar,
                    Tarih = s.Tarih,
                    OdemeYontemi = s.OdemeYontemi,
                    TaksitSayisi = Math.Max(1, s.TaksitSayisi),
                    Aciklama = s.Aciklama ?? string.Empty
                });
            }

            db.SaveChanges();
            transaction.Commit();
            return gelen.Count;
        }

        #endregion
    }
}
