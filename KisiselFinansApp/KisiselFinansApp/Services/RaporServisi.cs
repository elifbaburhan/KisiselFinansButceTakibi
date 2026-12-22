using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using KisiselFinansApp.Data;
using KisiselFinansApp.Models;
using KisiselFinansApp.Models.Raporlar;
using Microsoft.EntityFrameworkCore;

namespace KisiselFinansApp.Services
{
    /// <summary>Dönem özetleri, bütçe durumu ve dışa aktarma işlemleri.</summary>
    public interface IRaporServisi
    {
        AylikOzetRaporu AylikOzetHazirla(int ay, int yil);
        List<ButceEsikDurumu> ButceDurumuGetir(int ay, int yil);
        void CsvDisaAktar(string dosyaYolu);
        void JsonDisaAktar(string dosyaYolu);
    }

    public sealed class RaporServisi : IRaporServisi
    {
        private readonly Func<FinansDbContext> _baglamFabrikasi;
        private readonly IFinansServisi _finansServisi;

        public RaporServisi(IFinansServisi finansServisi) : this(finansServisi, () => new FinansDbContext())
        {
        }

        public RaporServisi(IFinansServisi finansServisi, Func<FinansDbContext> baglamFabrikasi)
        {
            _finansServisi = finansServisi ?? throw new ArgumentNullException(nameof(finansServisi));
            _baglamFabrikasi = baglamFabrikasi ?? throw new ArgumentNullException(nameof(baglamFabrikasi));
        }

        public AylikOzetRaporu AylikOzetHazirla(int ay, int yil)
        {
            DonemiDogrula(ay, yil);
            var referans = new DateTime(yil, ay, 1);

            // Trend için son 6 ayın işlemleri tek sorguda alınır.
            var tumIslemler = _finansServisi.IslemleriGetir(referans.AddMonths(-5), referans.AddMonths(1).AddDays(-1));
            var donem = tumIslemler.Where(i => i.Tarih.Year == yil && i.Tarih.Month == ay).ToList();

            decimal gelir = donem.Where(i => i.Tur == IslemTuru.Gelir).Sum(i => i.Tutar);
            decimal gider = donem.Where(i => i.Tur == IslemTuru.Gider).Sum(i => i.Tutar);

            var dagilim = donem
                .Where(i => i.Tur == IslemTuru.Gider)
                .GroupBy(i => i.Kategori)
                .Select(g => new { Kategori = g.Key, Tutar = g.Sum(i => i.Tutar) })
                .OrderByDescending(x => x.Tutar)
                .Select(x => new KategoriSatiri(x.Kategori, x.Tutar, gider <= 0 ? 0 : (double)(x.Tutar / gider * 100m)))
                .ToList();

            var trend = Enumerable.Range(0, 6)
                .Select(i => referans.AddMonths(i - 5))
                .Select(d =>
                {
                    var ayIslemleri = tumIslemler.Where(x => x.Tarih.Year == d.Year && x.Tarih.Month == d.Month).ToList();
                    return new TrendSatiri(d.ToString("MM/yyyy"),
                        ayIslemleri.Where(x => x.Tur == IslemTuru.Gelir).Sum(x => x.Tutar),
                        ayIslemleri.Where(x => x.Tur == IslemTuru.Gider).Sum(x => x.Tutar));
                })
                .ToList();

            return new AylikOzetRaporu
            {
                Ay = ay,
                Yil = yil,
                ToplamGelir = gelir,
                ToplamGider = gider,
                IslemSayisi = donem.Count,
                GelecekTaksitYuku = GelecekTaksitYukuHesapla(referans),
                KategoriDagilimi = dagilim,
                AylikTrend = trend,
                ButceDurumu = ButceDurumuGetir(ay, yil)
            };
        }

        /// <summary>
        /// Her gider kategorisi için, seçili ayda veya öncesinde tanımlanmış en güncel limiti
        /// o ayki harcamayla karşılaştırır.
        /// </summary>
        public List<ButceEsikDurumu> ButceDurumuGetir(int ay, int yil)
        {
            DonemiDogrula(ay, yil);
            int anahtar = yil * 100 + ay;

            using var db = _baglamFabrikasi();
            var limitler = db.ButceHedefleri.AsNoTracking().Include(b => b.Kategori)
                .Where(b => b.Yil * 100 + b.Ay <= anahtar)
                .AsEnumerable()
                .GroupBy(b => b.KategoriId)
                .Select(g => g.OrderByDescending(b => b.DonemAnahtari).First())
                .ToList();

            var bas = new DateTime(yil, ay, 1);
            var bit = bas.AddMonths(1);
            var harcamalar = db.Islemler.AsNoTracking()
                .Where(i => i.Tur == IslemTuru.Gider && i.Tarih >= bas && i.Tarih < bit)
                .Select(i => new { i.KategoriId, i.Tutar })
                .AsEnumerable()
                .GroupBy(i => i.KategoriId)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Tutar));

            return limitler
                .Select(l => new ButceEsikDurumu
                {
                    KategoriId = l.KategoriId,
                    Kategori = l.Kategori?.Ad ?? "?",
                    Limit = l.AylikLimit,
                    Harcanan = harcamalar.GetValueOrDefault(l.KategoriId)
                })
                .OrderByDescending(d => d.KullanimYuzdesi)
                .ToList();
        }

        /// <summary>Taksitli giderlerin seçili aydan sonraki 3 aya düşen taksitlerinin toplamı.</summary>
        private decimal GelecekTaksitYukuHesapla(DateTime referansAy)
        {
            using var db = _baglamFabrikasi();
            var taksitliler = db.Islemler.AsNoTracking()
                .Where(i => i.Tur == IslemTuru.Gider && i.TaksitSayisi > 1)
                .ToList();

            decimal toplam = 0m;
            foreach (var islem in taksitliler)
            {
                int alisAyi = islem.Tarih.Year * 12 + islem.Tarih.Month;
                for (int ileri = 1; ileri <= 3; ileri++)
                {
                    var hedef = referansAy.AddMonths(ileri);
                    int taksitNo = hedef.Year * 12 + hedef.Month - alisAyi; // 0 = alış ayı
                    if (taksitNo >= 1 && taksitNo < islem.TaksitSayisi)
                        toplam += islem.AylikTaksit;
                }
            }
            return toplam;
        }

        public void CsvDisaAktar(string dosyaYolu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Id;Tarih;Tur;Kategori;Hesap;OdemeYontemi;Tutar;TaksitSayisi;Aciklama");
            foreach (var i in _finansServisi.IslemleriGetir())
            {
                sb.AppendLine(string.Join(";",
                    i.Id,
                    i.Tarih.ToString("yyyy-MM-dd"),
                    i.Tur,
                    Temizle(i.Kategori),
                    Temizle(i.Hesap),
                    i.OdemeYontemi,
                    i.Tutar.ToString(CultureInfo.InvariantCulture),
                    i.TaksitSayisi,
                    Temizle(i.Aciklama)));
            }
            File.WriteAllText(dosyaYolu, sb.ToString(), new UTF8Encoding(true));
        }

        public void JsonDisaAktar(string dosyaYolu)
        {
            var secenekler = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            File.WriteAllText(dosyaYolu, JsonSerializer.Serialize(_finansServisi.IslemleriGetir(), secenekler), Encoding.UTF8);
        }

        private static string Temizle(string metin) => metin.Replace(";", ",").Replace("\r", " ").Replace("\n", " ");

        private static void DonemiDogrula(int ay, int yil)
        {
            if (ay < 1 || ay > 12) throw new ArgumentOutOfRangeException(nameof(ay), "Ay 1 ile 12 arasında olmalıdır.");
            if (yil < 2000 || yil > 2100) throw new ArgumentOutOfRangeException(nameof(yil), "Yıl 2000 ile 2100 arasında olmalıdır.");
        }
    }
}
