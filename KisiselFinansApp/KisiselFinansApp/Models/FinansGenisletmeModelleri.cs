using System;
using System.Collections.Generic;

namespace KisiselFinansApp.Models
{
    public enum OdemeYontemi
    {
        Nakit = 1,
        BankaKarti = 2,
        KrediKarti = 3
    }

    public sealed class KategoriTanim
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = "Gider";
        public bool VarsayilanMi { get; set; }
    }

    public sealed class FinansKaydi
    {
        public int Id { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Today;
        public string Tur { get; set; } = "Gider";
        public string Kategori { get; set; } = "Market / Gıda";
        public string HesapAdi { get; set; } = "Vadesiz Hesap";
        public OdemeYontemi OdemeYontemi { get; set; } = OdemeYontemi.BankaKarti;
        public decimal Tutar { get; set; }
        public string Not { get; set; } = string.Empty;
        public bool TaksitliMi { get; set; }
        public int TaksitSayisi { get; set; } = 1;
        public int KalanTaksitAy { get; set; }
    }

    public sealed class TekrarlayanSabit
    {
        public int Id { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public string Tur { get; set; } = "Gider";
        public string Kategori { get; set; } = "Kira / Faturalar";
        public string HesapAdi { get; set; } = "Vadesiz Hesap";
        public OdemeYontemi OdemeYontemi { get; set; } = OdemeYontemi.BankaKarti;
        public decimal Tutar { get; set; }
        public int AyinGunu { get; set; } = 1;
        public bool AktifMi { get; set; } = true;
    }

    public sealed class BirikimKumbarasi
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public decimal MevcutTutar { get; set; }
        public decimal HedefTutar { get; set; }
        public double TamamlanmaOrani => HedefTutar <= 0 ? 0 : Math.Min(100.0, (double)(MevcutTutar / HedefTutar * 100m));
    }

    public sealed class ButceEsikDurumu
    {
        public string Kategori { get; set; } = string.Empty;
        public decimal Harcanan { get; set; }
        public decimal Limit { get; set; }
        public double KullanimYuzdesi => Limit <= 0 ? 0 : (double)(Harcanan / Limit * 100m);
        public string Seviye => KullanimYuzdesi >= 90 ? "KIRMIZI (%90+)" : KullanimYuzdesi >= 75 ? "SARI (%75+)" : "YEŞİL";
    }

    public sealed class AylikOzetRaporu
    {
        public decimal ToplamGelir { get; set; }
        public decimal ToplamGider { get; set; }
        public decimal NetBakiye => ToplamGelir - ToplamGider;
        public double TasarrufOrani => ToplamGelir <= 0 ? 0 : (double)((ToplamGelir - ToplamGider) / ToplamGelir * 100m);
        public decimal GelecekAyTaksitYuku { get; set; }
        public Dictionary<string, decimal> KategoriDagilimi { get; set; } = new();
        public Dictionary<string, (decimal Gelir, decimal Gider)> AylikTrend { get; set; } = new();
    }
}