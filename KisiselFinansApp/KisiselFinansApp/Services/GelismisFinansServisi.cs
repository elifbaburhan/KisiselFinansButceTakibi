using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KisiselFinansApp.Models;

namespace KisiselFinansApp.Services
{
    public sealed class GelismisFinansServisi
    {
        private readonly List<KategoriTanim> _kategoriler = new();
        private readonly List<FinansKaydi> _kayitlar = new();
        private readonly List<TekrarlayanSabit> _sabitler = new();
        private readonly List<BirikimKumbarasi> _kumbaralar = new();
        private readonly Dictionary<string, decimal> _kategoriLimitleri = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, decimal> _hesapBakiyeleri = new(StringComparer.OrdinalIgnoreCase);

        private int _nextId = 1;

        public string SonKategori { get; set; } = "Market / Gıda";
        public OdemeYontemi SonOdemeYontemi { get; set; } = OdemeYontemi.BankaKarti;
        public string SonHesapAdi { get; set; } = "Vadesiz Hesap";

        public GelismisFinansServisi()
        {
            VarsayilanVerileriYukle();
        }

        private void VarsayilanVerileriYukle()
        {
            _hesapBakiyeleri["Nakit"] = 2500m;
            _hesapBakiyeleri["Vadesiz Hesap"] = 18500m;
            _hesapBakiyeleri["Birikim Hesabı"] = 35000m;

            string[] giderKategorileri =
            {
                "Kira / Faturalar",
                "Market / Gıda",
                "Ulaşım",
                "Eğitim / Kitap",
                "Sosyal / Kafe"
            };

            foreach (string ad in giderKategorileri)
                _kategoriler.Add(new KategoriTanim { Id = _nextId++, Ad = ad, Tur = "Gider", VarsayilanMi = true });

            _kategoriler.Add(new KategoriTanim { Id = _nextId++, Ad = "Maaş / Gelir", Tur = "Gelir", VarsayilanMi = true });

            _kategoriLimitleri["Sosyal / Kafe"] = 2500m;
            _kategoriLimitleri["Market / Gıda"] = 8000m;
            _kategoriLimitleri["Ulaşım"] = 3000m;

            _sabitler.Add(new TekrarlayanSabit
            {
                Id = _nextId++,
                Baslik = "Aylık Maaş",
                Tur = "Gelir",
                Kategori = "Maaş / Gelir",
                HesapAdi = "Vadesiz Hesap",
                OdemeYontemi = OdemeYontemi.BankaKarti,
                Tutar = 45000m,
                AyinGunu = 15,
                AktifMi = true
            });

            _sabitler.Add(new TekrarlayanSabit
            {
                Id = _nextId++,
                Baslik = "İnternet & Abonelik",
                Tur = "Gider",
                Kategori = "Kira / Faturalar",
                HesapAdi = "Vadesiz Hesap",
                OdemeYontemi = OdemeYontemi.BankaKarti,
                Tutar = 950m,
                AyinGunu = 10,
                AktifMi = true
            });

            _kumbaralar.Add(new BirikimKumbarasi { Id = _nextId++, Ad = "Acil Durum Fonu", MevcutTutar = 22000m, HedefTutar = 50000m });
            _kumbaralar.Add(new BirikimKumbarasi { Id = _nextId++, Ad = "Bilgisayar / Ekipman", MevcutTutar = 14500m, HedefTutar = 40000m });
            _kumbaralar.Add(new BirikimKumbarasi { Id = _nextId++, Ad = "Tatil Kumbarası", MevcutTutar = 6000m, HedefTutar = 20000m });
        }

        public IReadOnlyList<KategoriTanim> KategorileriGetir(string? tur = null) =>
            string.IsNullOrWhiteSpace(tur)
                ? _kategoriler.ToList()
                : _kategoriler.Where(x => x.Tur.Equals(tur, StringComparison.OrdinalIgnoreCase)).ToList();

        public void KategoriEkleVeyaDuzenle(int? id, string ad, string tur)
        {
            if (string.IsNullOrWhiteSpace(ad))
                throw new ArgumentException("Kategori adı boş olamaz.");

            if (id.HasValue)
            {
                var mevcut = _kategoriler.FirstOrDefault(x => x.Id == id.Value);
                if (mevcut != null)
                {
                    mevcut.Ad = ad.Trim();
                    mevcut.Tur = tur;
                    return;
                }
            }

            _kategoriler.Add(new KategoriTanim
            {
                Id = _nextId++,
                Ad = ad.Trim(),
                Tur = tur,
                VarsayilanMi = false
            });
        }

        public Dictionary<string, decimal> HesapBakiyeleriniGetir() =>
            new(_hesapBakiyeleri, StringComparer.OrdinalIgnoreCase);

        public List<FinansKaydi> HesapGecmisiniGetir(string hesapAdi, int? ay = null, int? yil = null)
        {
            if (string.IsNullOrWhiteSpace(hesapAdi))
                return new List<FinansKaydi>();

            return _kayitlar
                .Where(x => x.HesapAdi.Equals(hesapAdi.Trim(), StringComparison.OrdinalIgnoreCase))
                .Where(x => !ay.HasValue || x.Tarih.Month == ay.Value)
                .Where(x => !yil.HasValue || x.Tarih.Year == yil.Value)
                .OrderByDescending(x => x.Tarih)
                .ThenByDescending(x => x.Id)
                .ToList();
        }

        public void KayitEkle(FinansKaydi kayit)
        {
            if (kayit.Tutar <= 0)
                throw new ArgumentException("Tutar sıfırdan büyük olmalıdır.");

            kayit.Id = _nextId++;
            _kayitlar.Add(kayit);

            SonKategori = kayit.Kategori;
            SonOdemeYontemi = kayit.OdemeYontemi;
            SonHesapAdi = kayit.HesapAdi;

            if (_hesapBakiyeleri.ContainsKey(kayit.HesapAdi))
            {
                decimal etki = kayit.Tur == "Gelir" ? kayit.Tutar : -kayit.Tutar;
                _hesapBakiyeleri[kayit.HesapAdi] += etki;
            }
        }

        public void KayitGuncelle(FinansKaydi guncel)
        {
            var eski = _kayitlar.FirstOrDefault(x => x.Id == guncel.Id);
            if (eski == null)
                throw new InvalidOperationException("Güncellenecek kayıt bulunamadı.");

            if (_hesapBakiyeleri.ContainsKey(eski.HesapAdi))
                _hesapBakiyeleri[eski.HesapAdi] -= eski.Tur == "Gelir" ? eski.Tutar : -eski.Tutar;

            eski.Tarih = guncel.Tarih;
            eski.Tur = guncel.Tur;
            eski.Kategori = guncel.Kategori;
            eski.HesapAdi = guncel.HesapAdi;
            eski.OdemeYontemi = guncel.OdemeYontemi;
            eski.Tutar = guncel.Tutar;
            eski.Not = guncel.Not;
            eski.TaksitliMi = guncel.TaksitliMi;
            eski.TaksitSayisi = guncel.TaksitSayisi;
            eski.KalanTaksitAy = guncel.KalanTaksitAy;

            if (_hesapBakiyeleri.ContainsKey(eski.HesapAdi))
                _hesapBakiyeleri[eski.HesapAdi] += eski.Tur == "Gelir" ? eski.Tutar : -eski.Tutar;
        }

        public void KayitSil(int id)
        {
            var kayit = _kayitlar.FirstOrDefault(x => x.Id == id);
            if (kayit == null)
                return;

            if (_hesapBakiyeleri.ContainsKey(kayit.HesapAdi))
                _hesapBakiyeleri[kayit.HesapAdi] -= kayit.Tur == "Gelir" ? kayit.Tutar : -kayit.Tutar;

            _kayitlar.Remove(kayit);
        }

        public List<FinansKaydi> Filtrele(
            DateTime? baslangic,
            DateTime? bitis,
            string? kategori,
            decimal? minTutar,
            decimal? maxTutar,
            string? aramaMetni)
        {
            return _kayitlar
                .Where(x => !baslangic.HasValue || x.Tarih.Date >= baslangic.Value.Date)
                .Where(x => !bitis.HasValue || x.Tarih.Date <= bitis.Value.Date)
                .Where(x => string.IsNullOrWhiteSpace(kategori) || kategori == "Tümü" || x.Kategori.Equals(kategori, StringComparison.OrdinalIgnoreCase))
                .Where(x => !minTutar.HasValue || x.Tutar >= minTutar.Value)
                .Where(x => !maxTutar.HasValue || maxTutar.Value <= 0 || x.Tutar <= maxTutar.Value)
                .Where(x => string.IsNullOrWhiteSpace(aramaMetni) ||
                            x.Not.Contains(aramaMetni, StringComparison.OrdinalIgnoreCase) ||
                            x.Kategori.Contains(aramaMetni, StringComparison.OrdinalIgnoreCase) ||
                            x.HesapAdi.Contains(aramaMetni, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => x.Tarih)
                .ToList();
        }

        public void LimitKaydet(string kategori, decimal limit)
        {
            if (string.IsNullOrWhiteSpace(kategori) || limit <= 0)
                throw new ArgumentException("Geçerli bir kategori ve pozitif bütçe limiti girin.");

            _kategoriLimitleri[kategori] = limit;
        }

        public List<ButceEsikDurumu> EsikDurumlariniGetir(int ay, int yil)
        {
            var donemGiderleri = _kayitlar
                .Where(x => x.Tur == "Gider" && x.Tarih.Month == ay && x.Tarih.Year == yil)
                .GroupBy(x => x.Kategori)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Tutar), StringComparer.OrdinalIgnoreCase);

            return _kategoriLimitleri.Select(kvp => new ButceEsikDurumu
            {
                Kategori = kvp.Key,
                Harcanan = donemGiderleri.TryGetValue(kvp.Key, out var h) ? h : 0m,
                Limit = kvp.Value
            }).ToList();
        }

        public IReadOnlyList<TekrarlayanSabit> SabitleriGetir() => _sabitler.ToList();

        public void SabitEkle(TekrarlayanSabit sabit)
        {
            sabit.Id = _nextId++;
            sabit.AyinGunu = Math.Clamp(sabit.AyinGunu, 1, 28);
            _sabitler.Add(sabit);
        }

        public int TekrarlayanlariOlustur(int ay, int yil)
        {
            int eklenen = 0;
            foreach (var sabit in _sabitler.Where(s => s.AktifMi))
            {
                var tarih = new DateTime(yil, ay, Math.Min(sabit.AyinGunu, DateTime.DaysInMonth(yil, ay)));
                bool zatenVar = _kayitlar.Any(k =>
                    k.Tarih.Year == yil &&
                    k.Tarih.Month == ay &&
                    k.Not.Equals($"[Sabit] {sabit.Baslik}", StringComparison.OrdinalIgnoreCase));

                if (!zatenVar)
                {
                    KayitEkle(new FinansKaydi
                    {
                        Tarih = tarih,
                        Tur = sabit.Tur,
                        Kategori = sabit.Kategori,
                        HesapAdi = sabit.HesapAdi,
                        OdemeYontemi = sabit.OdemeYontemi,
                        Tutar = sabit.Tutar,
                        Not = $"[Sabit] {sabit.Baslik}"
                    });
                    eklenen++;
                }
            }
            return eklenen;
        }

        public IReadOnlyList<BirikimKumbarasi> KumbaralariGetir() => _kumbaralar.ToList();

        public void KumbaraEkleVeyaParaEkle(string ad, decimal hedefTutar, decimal eklenecekTutar)
        {
            var mevcut = _kumbaralar.FirstOrDefault(k => k.Ad.Equals(ad, StringComparison.OrdinalIgnoreCase));
            if (mevcut == null)
            {
                _kumbaralar.Add(new BirikimKumbarasi
                {
                    Id = _nextId++,
                    Ad = ad.Trim(),
                    HedefTutar = Math.Max(1m, hedefTutar),
                    MevcutTutar = Math.Max(0m, eklenecekTutar)
                });
            }
            else
            {
                if (hedefTutar > 0)
                    mevcut.HedefTutar = hedefTutar;
                mevcut.MevcutTutar = Math.Max(0m, mevcut.MevcutTutar + eklenecekTutar);
            }
        }

        public AylikOzetRaporu AylikOzetHazirla(int ay, int yil)
        {
            var donemKayitlari = _kayitlar.Where(x => x.Tarih.Month == ay && x.Tarih.Year == yil).ToList();

            decimal gelir = donemKayitlari.Where(x => x.Tur == "Gelir").Sum(x => x.Tutar);
            decimal gider = donemKayitlari.Where(x => x.Tur == "Gider").Sum(x => x.Tutar);

            decimal taksitYuku = _kayitlar
                .Where(x => x.Tur == "Gider" && x.TaksitliMi && x.KalanTaksitAy > 0 && x.TaksitSayisi > 0)
                .Sum(x => (x.Tutar / x.TaksitSayisi) * Math.Min(x.KalanTaksitAy, 3));

            var kategoriDagilimi = donemKayitlari
                .Where(x => x.Tur == "Gider")
                .GroupBy(x => x.Kategori)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Tutar));

            var trend = new Dictionary<string, (decimal Gelir, decimal Gider)>();
            var referansTarih = new DateTime(yil, ay, 1);
            for (int i = 5; i >= 0; i--)
            {
                var d = referansTarih.AddMonths(-i);
                var ayKayitlari = _kayitlar.Where(k => k.Tarih.Year == d.Year && k.Tarih.Month == d.Month);
                trend[d.ToString("MM/yyyy")] = (
                    ayKayitlari.Where(k => k.Tur == "Gelir").Sum(k => k.Tutar),
                    ayKayitlari.Where(k => k.Tur == "Gider").Sum(k => k.Tutar)
                );
            }

            return new AylikOzetRaporu
            {
                ToplamGelir = gelir,
                ToplamGider = gider,
                GelecekAyTaksitYuku = taksitYuku,
                KategoriDagilimi = kategoriDagilimi,
                AylikTrend = trend
            };
        }

        public string GunlukRitmiMetinGetir(int ay, int yil)
        {
            var gruplar = _kayitlar
                .Where(x => x.Tur == "Gider" && x.Tarih.Month == ay && x.Tarih.Year == yil)
                .GroupBy(x => x.Tarih.Day)
                .OrderByDescending(g => g.Sum(i => i.Tutar))
                .Take(5)
                .Select(g => $"Ayın {g.Key}. günü: {g.Sum(i => i.Tutar):N2} TL")
                .ToList();

            return gruplar.Count == 0
                ? "Bu ay için günlük gider sıçraması kaydı bulunmuyor."
                : string.Join(Environment.NewLine, gruplar);
        }

        public void CsvDisaAktar(string dosyaYolu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Id;Tarih;Tur;Kategori;Hesap;OdemeYontemi;Tutar;Taksitli;TaksitSayisi;KalanTaksitAy;Not");
            foreach (var k in _kayitlar)
            {
                sb.AppendLine(string.Join(";",
                    k.Id,
                    k.Tarih.ToString("yyyy-MM-dd"),
                    k.Tur,
                    k.Kategori,
                    k.HesapAdi,
                    k.OdemeYontemi,
                    k.Tutar.ToString(CultureInfo.InvariantCulture),
                    k.TaksitliMi,
                    k.TaksitSayisi,
                    k.KalanTaksitAy,
                    k.Not.Replace(";", ",")));
            }
            File.WriteAllText(dosyaYolu, sb.ToString(), Encoding.UTF8);
        }

        public void JsonDisaAktar(string dosyaYolu)
        {
            var json = JsonSerializer.Serialize(_kayitlar, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(dosyaYolu, json, Encoding.UTF8);
        }

        public int JsonIceAktar(string dosyaYolu)
        {
            if (!File.Exists(dosyaYolu))
                throw new FileNotFoundException("Seçilen dosya bulunamadı.", dosyaYolu);

            string json = File.ReadAllText(dosyaYolu, Encoding.UTF8);
            var gelen = JsonSerializer.Deserialize<List<FinansKaydi>>(json) ?? new List<FinansKaydi>();
            foreach (var item in gelen)
            {
                item.Id = 0;
                KayitEkle(item);
            }
            return gelen.Count;
        }
    }
}