using System;
using System.Collections.Generic;
using System.Linq;
using KisiselFinansApp.Data;
using KisiselFinansApp.Models;
using Microsoft.EntityFrameworkCore;

namespace KisiselFinansApp.Services
{
    public class FinansYonetimServisi : IFinansServisi
    {
        private readonly Func<FinansDbContext> _contextFactory;

        public FinansYonetimServisi()
            : this(() => new FinansDbContext())
        {
        }

        public FinansYonetimServisi(Func<FinansDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public void VeritabaniniHazirla()
        {
            try
            {
                using var db = _contextFactory();
                db.Database.EnsureCreated();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Veritabanı başlatılırken hata oluştu: {ex.Message}", ex);
            }
        }

        public List<Kategori> KategorileriGetir(string? turFiltresi = null)
        {
            using var db = _contextFactory();
            IQueryable<Kategori> sorgu = db.Kategoriler.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(turFiltresi))
            {
                sorgu = sorgu.Where(k => k.Tur == turFiltresi);
            }

            return sorgu.OrderBy(k => k.Ad).ToList();
        }

        public List<Hesap> HesaplariGetir()
        {
            using var db = _contextFactory();
            return db.Hesaplar.AsNoTracking().OrderBy(h => h.Ad).ToList();
        }

        public List<Islem> IslemleriGetir(int? ay = null, int? yil = null)
        {
            using var db = _contextFactory();
            IQueryable<Islem> sorgu = db.Islemler
                .AsNoTracking()
                .Include(i => i.Hesap)
                .Include(i => i.Kategori);

            if (ay.HasValue && yil.HasValue)
            {
                sorgu = sorgu.Where(i => i.Tarih.Month == ay.Value && i.Tarih.Year == yil.Value);
            }

            return sorgu.OrderByDescending(i => i.Tarih).ThenByDescending(i => i.Id).ToList();
        }

        public List<ButceHedefi> ButceHedefleriniGetir(int ay, int yil)
        {
            using var db = _contextFactory();
            return db.ButceHedefleri
                .AsNoTracking()
                .Include(b => b.Kategori)
                .Where(b => b.Ay == ay && b.Yil == yil)
                .OrderBy(b => b.Kategori!.Ad)
                .ToList();
        }

        public void IslemEkle(int hesapId, int kategoriId, string tur, decimal tutar, DateTime tarih, string aciklama)
        {
            GirdiDogrula(hesapId, kategoriId, tur, tutar);

            try
            {
                using var db = _contextFactory();
                using var tx = db.Database.BeginTransaction();

                Hesap hesap = db.Hesaplar.FirstOrDefault(h => h.Id == hesapId)
                    ?? throw new InvalidOperationException("Seçilen hesap bulunamadı.");

                Kategori kategori = db.Kategoriler.FirstOrDefault(k => k.Id == kategoriId)
                    ?? throw new InvalidOperationException("Seçilen kategori bulunamadı.");

                BakiyeUygula(hesap, tur, tutar, geriAl: false);

                var yeniIslem = new Islem
                {
                    HesapId = hesap.Id,
                    KategoriId = kategori.Id,
                    Tur = tur,
                    Tutar = tutar,
                    Tarih = tarih.Date,
                    Aciklama = string.IsNullOrWhiteSpace(aciklama) ? kategori.Ad : aciklama.Trim()
                };

                db.Islemler.Add(yeniIslem);
                db.SaveChanges();
                tx.Commit();
            }
            catch (Exception ex) when (ex is not ArgumentException && ex is not InvalidOperationException)
            {
                throw new InvalidOperationException($"İşlem kaydedilirken veritabanı hatası oluştu: {ex.Message}", ex);
            }
        }

        public void IslemGuncelle(int islemId, int hesapId, int kategoriId, string tur, decimal tutar, DateTime tarih, string aciklama)
        {
            GirdiDogrula(hesapId, kategoriId, tur, tutar);

            try
            {
                using var db = _contextFactory();
                using var tx = db.Database.BeginTransaction();

                Islem mevcutIslem = db.Islemler.FirstOrDefault(i => i.Id == islemId)
                    ?? throw new InvalidOperationException("Güncellenecek işlem bulunamadı.");

                Hesap eskiHesap = db.Hesaplar.FirstOrDefault(h => h.Id == mevcutIslem.HesapId)
                    ?? throw new InvalidOperationException("Eski hesap kaydı bulunamadı.");

                BakiyeUygula(eskiHesap, mevcutIslem.Tur, mevcutIslem.Tutar, geriAl: true);

                Hesap yeniHesap = eskiHesap.Id == hesapId
                    ? eskiHesap
                    : (db.Hesaplar.FirstOrDefault(h => h.Id == hesapId)
                        ?? throw new InvalidOperationException("Yeni hesap bulunamadı."));

                Kategori kategori = db.Kategoriler.FirstOrDefault(k => k.Id == kategoriId)
                    ?? throw new InvalidOperationException("Seçilen kategori bulunamadı.");

                BakiyeUygula(yeniHesap, tur, tutar, geriAl: false);

                mevcutIslem.HesapId = yeniHesap.Id;
                mevcutIslem.KategoriId = kategori.Id;
                mevcutIslem.Tur = tur;
                mevcutIslem.Tutar = tutar;
                mevcutIslem.Tarih = tarih.Date;
                mevcutIslem.Aciklama = string.IsNullOrWhiteSpace(aciklama) ? kategori.Ad : aciklama.Trim();

                db.SaveChanges();
                tx.Commit();
            }
            catch (Exception ex) when (ex is not ArgumentException && ex is not InvalidOperationException)
            {
                throw new InvalidOperationException($"İşlem güncellenirken veritabanı hatası oluştu: {ex.Message}", ex);
            }
        }

        public void IslemSil(int islemId)
        {
            try
            {
                using var db = _contextFactory();
                using var tx = db.Database.BeginTransaction();

                Islem islem = db.Islemler.FirstOrDefault(i => i.Id == islemId)
                    ?? throw new InvalidOperationException("Silinecek işlem bulunamadı.");

                Hesap hesap = db.Hesaplar.FirstOrDefault(h => h.Id == islem.HesapId)
                    ?? throw new InvalidOperationException("İlgili hesap bulunamadı.");

                BakiyeUygula(hesap, islem.Tur, islem.Tutar, geriAl: true);
                db.Islemler.Remove(islem);
                db.SaveChanges();
                tx.Commit();
            }
            catch (Exception ex) when (ex is not InvalidOperationException)
            {
                throw new InvalidOperationException($"İşlem silinirken hata oluştu: {ex.Message}", ex);
            }
        }

        public void ButceHedefiKaydet(int kategoriId, int ay, int yil, decimal aylikLimit)
        {
            if (kategoriId <= 0)
                throw new ArgumentException("Geçerli bir kategori seçmelisiniz.");
            if (ay < 1 || ay > 12)
                throw new ArgumentException("Ay değeri 1 ile 12 arasında olmalıdır.");
            if (yil < 2000 || yil > 2100)
                throw new ArgumentException("Geçerli bir yıl girmelisiniz.");
            if (aylikLimit <= 0)
                throw new ArgumentException("Aylık bütçe limiti sıfırdan büyük olmalıdır.");

            try
            {
                using var db = _contextFactory();
                ButceHedefi? hedef = db.ButceHedefleri
                    .FirstOrDefault(b => b.KategoriId == kategoriId && b.Ay == ay && b.Yil == yil);

                if (hedef == null)
                {
                    db.ButceHedefleri.Add(new ButceHedefi
                    {
                        KategoriId = kategoriId,
                        Ay = ay,
                        Yil = yil,
                        AylikLimit = aylikLimit
                    });
                }
                else
                {
                    hedef.AylikLimit = aylikLimit;
                }

                db.SaveChanges();
            }
            catch (Exception ex) when (ex is not ArgumentException)
            {
                throw new InvalidOperationException($"Bütçe hedefi kaydedilirken hata oluştu: {ex.Message}", ex);
            }
        }

        public Dictionary<string, (decimal Harcanan, decimal Limit)> AylikButceDurumuGetir(int ay, int yil)
        {
            using var db = _contextFactory();

            var giderler = db.Islemler
                .AsNoTracking()
                .Include(i => i.Kategori)
                .Where(i => i.Tur == "Gider" && i.Tarih.Month == ay && i.Tarih.Year == yil)
                .GroupBy(i => i.Kategori!.Ad)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Tutar));

            var hedefler = db.ButceHedefleri
                .AsNoTracking()
                .Include(b => b.Kategori)
                .Where(b => b.Ay == ay && b.Yil == yil)
                .ToList();

            var sonuc = new Dictionary<string, (decimal Harcanan, decimal Limit)>();

            foreach (var hedef in hedefler)
            {
                string kategoriAdi = hedef.Kategori?.Ad ?? $"Kategori #{hedef.KategoriId}";
                decimal harcanan = giderler.TryGetValue(kategoriAdi, out decimal h) ? h : 0m;
                sonuc[kategoriAdi] = (harcanan, hedef.AylikLimit);
            }

            return sonuc;
        }

        private static void GirdiDogrula(int hesapId, int kategoriId, string tur, decimal tutar)
        {
            if (hesapId <= 0)
                throw new ArgumentException("Lütfen bir hesap seçin.");
            if (kategoriId <= 0)
                throw new ArgumentException("Lütfen bir kategori seçin.");
            if (tur != "Gelir" && tur != "Gider")
                throw new ArgumentException("İşlem türü yalnızca 'Gelir' veya 'Gider' olabilir.");
            if (tutar <= 0)
                throw new ArgumentException("Tutar sıfırdan büyük olmalıdır.");
        }

        private static void BakiyeUygula(Hesap hesap, string tur, decimal tutar, bool geriAl)
        {
            decimal carpan = geriAl ? -1m : 1m;
            if (tur == "Gelir")
            {
                hesap.Bakiye += tutar * carpan;
            }
            else if (tur == "Gider")
            {
                hesap.Bakiye -= tutar * carpan;
            }
        }
    }
}