using System;
using System.Collections.Generic;

namespace KisiselFinansApp.Models.Raporlar
{
    // Arayüzde listelenen, veritabanından türetilmiş salt-okunur görünüm modelleri.

    public sealed record IslemSatiri(
        int Id,
        DateTime Tarih,
        string Tur,
        int KategoriId,
        string Kategori,
        int HesapId,
        string Hesap,
        OdemeYontemi OdemeYontemi,
        decimal Tutar,
        int TaksitSayisi,
        string Aciklama)
    {
        public bool TaksitliMi => TaksitSayisi > 1;
    }

    public sealed record HesapOzeti(int Id, string Hesap, decimal AcilisBakiyesi, decimal Bakiye);

    public sealed record KategoriSatiri(string Kategori, decimal Tutar, double Pay);

    public sealed record TrendSatiri(string Donem, decimal Gelir, decimal Gider)
    {
        public decimal Net => Gelir - Gider;
    }

    public sealed record SabitSatiri(
        int Id,
        string Baslik,
        string Tur,
        string Kategori,
        string Hesap,
        decimal Tutar,
        int AyinGunu,
        bool AktifMi);

    public sealed class ButceEsikDurumu
    {
        public int KategoriId { get; init; }
        public string Kategori { get; init; } = string.Empty;
        public decimal Harcanan { get; init; }
        public decimal Limit { get; init; }
        public double KullanimYuzdesi => Limit <= 0 ? 0 : (double)(Harcanan / Limit * 100m);
        public decimal Kalan => Limit - Harcanan;
        public string Seviye => KullanimYuzdesi >= 100 ? "Aşıldı"
                              : KullanimYuzdesi >= 90 ? "Kritik (%90+)"
                              : KullanimYuzdesi >= 75 ? "Dikkat (%75+)"
                              : "Normal";
    }

    public sealed class AylikOzetRaporu
    {
        public int Ay { get; init; }
        public int Yil { get; init; }
        public decimal ToplamGelir { get; init; }
        public decimal ToplamGider { get; init; }
        public int IslemSayisi { get; init; }
        public decimal NetBakiye => ToplamGelir - ToplamGider;
        public double TasarrufOrani => ToplamGelir <= 0 ? 0 : (double)(NetBakiye / ToplamGelir * 100m);

        /// <summary>Taksitli alışverişlerin önümüzdeki 3 aya düşen toplam yükü.</summary>
        public decimal GelecekTaksitYuku { get; init; }

        public IReadOnlyList<KategoriSatiri> KategoriDagilimi { get; init; } = Array.Empty<KategoriSatiri>();
        public IReadOnlyList<TrendSatiri> AylikTrend { get; init; } = Array.Empty<TrendSatiri>();
        public IReadOnlyList<ButceEsikDurumu> ButceDurumu { get; init; } = Array.Empty<ButceEsikDurumu>();
    }
}
