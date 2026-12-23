using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace KisiselFinansApp.Models
{
    /// <summary>Gelir veya gider kategorisi (ör. Market, Maaş).</summary>
    public class Kategori : TemelVarlik
    {
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = IslemTuru.Gider;
        public bool VarsayilanMi { get; set; }

        public ICollection<Islem> Islemler { get; set; } = new List<Islem>();
        public ICollection<ButceHedefi> ButceHedefleri { get; set; } = new List<ButceHedefi>();

        public override string VarlikAdi => "Kategori";

        protected override void DogrulamaKurallariniUygula(List<string> hatalar)
        {
            ZorunluMetin(hatalar, Ad, "Kategori adı", 50);
            GecerliTur(hatalar, Tur);
        }

        public override string ToString() => Ad;
    }

    public enum HesapTipi
    {
        Nakit = 1,
        BankaKarti = 2,
        KrediKarti = 3,
        Birikim = 4
    }

    /// <summary>Uygulamaya şifreyle giren kullanıcı. Şifrenin kendisi değil, tuzlu özeti saklanır.</summary>
    public class Kullanici : TemelVarlik
    {
        public string Ad { get; set; } = string.Empty;
        public byte[] SifreOzeti { get; set; } = Array.Empty<byte>();
        public byte[] SifreTuzu { get; set; } = Array.Empty<byte>();
        public int TekrarSayisi { get; set; }

        public override string VarlikAdi => "Kullanıcı";

        protected override void DogrulamaKurallariniUygula(List<string> hatalar)
        {
            ZorunluMetin(hatalar, Ad, "Ad", 50);
            if (SifreOzeti.Length == 0 || SifreTuzu.Length == 0) hatalar.Add("Şifre belirlenmelidir.");
        }
    }

    /// <summary>Para tutulan hesap (Nakit, banka hesabı, kredi kartı...).</summary>
    public class Hesap : TemelVarlik
    {
        public string Ad { get; set; } = string.Empty;

        /// <summary>Hesap açılırken girilen başlangıç bakiyesi. Güncel bakiye işlemlerden hesaplanır.</summary>
        public decimal AcilisBakiyesi { get; set; }

        /// <summary>Kartın/hesabın ait olduğu banka (nakit için boş kalabilir).</summary>
        public string Banka { get; set; } = string.Empty;
        public HesapTipi Tip { get; set; } = HesapTipi.BankaKarti;

        /// <summary>Kredi kartının toplam limiti; 0 = girilmemiş.</summary>
        public decimal KartLimiti { get; set; }

        public ICollection<Islem> Islemler { get; set; } = new List<Islem>();

        public override string VarlikAdi => "Hesap";

        protected override void DogrulamaKurallariniUygula(List<string> hatalar)
        {
            ZorunluMetin(hatalar, Ad, "Hesap adı", 50);
            if (Banka.Length > 50) hatalar.Add("Banka adı en fazla 50 karakter olabilir.");
            if (KartLimiti < 0) hatalar.Add("Kart limiti negatif olamaz.");
            if (KartLimiti > 0 && Tip != HesapTipi.KrediKarti) hatalar.Add("Limit yalnızca kredi kartına tanımlanabilir.");
        }

        public override string ToString() => Ad;
    }

    /// <summary>Tek bir gelir veya gider hareketi.</summary>
    public class Islem : TemelVarlik
    {
        public int HesapId { get; set; }
        public int KategoriId { get; set; }
        public int? TekrarlayanIslemId { get; set; }

        public string Tur { get; set; } = IslemTuru.Gider;
        public decimal Tutar { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Today;
        public string Aciklama { get; set; } = string.Empty;
        public OdemeYontemi OdemeYontemi { get; set; } = OdemeYontemi.BankaKarti;

        /// <summary>1 = tek çekim, 2 ve üzeri = taksitli.</summary>
        public int TaksitSayisi { get; set; } = 1;

        public Hesap? Hesap { get; set; }
        public Kategori? Kategori { get; set; }
        public TekrarlayanIslem? TekrarlayanIslem { get; set; }

        [NotMapped]
        public bool TaksitliMi => TaksitSayisi > 1;

        /// <summary>İşlemin hesap bakiyesine etkisi: gelir artırır, gider azaltır.</summary>
        [NotMapped]
        public decimal BakiyeEtkisi => Tur == IslemTuru.Gelir ? Tutar : -Tutar;

        /// <summary>Taksitli işlemlerde aylık taksit tutarı.</summary>
        [NotMapped]
        public decimal AylikTaksit => TaksitSayisi > 1 ? Math.Round(Tutar / TaksitSayisi, 2) : Tutar;

        public override string VarlikAdi => "İşlem";

        protected override void DogrulamaKurallariniUygula(List<string> hatalar)
        {
            GecerliTur(hatalar, Tur);
            if (Tutar <= 0) hatalar.Add("Tutar sıfırdan büyük olmalıdır.");
            if (Tutar > 100_000_000m) hatalar.Add("Tutar 100.000.000 ₺'yi geçemez.");
            if (HesapId <= 0 && Hesap == null) hatalar.Add("Bir hesap seçilmelidir.");
            if (KategoriId <= 0 && Kategori == null) hatalar.Add("Bir kategori seçilmelidir.");
            if (TaksitSayisi < 1 || TaksitSayisi > 36) hatalar.Add("Taksit sayısı 1 ile 36 arasında olmalıdır.");
            if (TaksitSayisi > 1 && Tur == IslemTuru.Gelir) hatalar.Add("Gelir işlemi taksitli olamaz.");
            if (Tarih.Year < 2000 || Tarih > DateTime.Today.AddYears(5)) hatalar.Add("Geçerli bir tarih girin.");
            if (Aciklama.Length > 250) hatalar.Add("Açıklama en fazla 250 karakter olabilir.");
        }
    }

    /// <summary>Bir kategori için belirli bir aydan itibaren geçerli aylık harcama limiti.</summary>
    public class ButceHedefi : TemelVarlik
    {
        public int KategoriId { get; set; }
        public int Ay { get; set; }
        public int Yil { get; set; }
        public decimal AylikLimit { get; set; }

        public Kategori? Kategori { get; set; }

        [NotMapped]
        public int DonemAnahtari => Yil * 100 + Ay;

        public override string VarlikAdi => "Bütçe hedefi";

        protected override void DogrulamaKurallariniUygula(List<string> hatalar)
        {
            if (KategoriId <= 0) hatalar.Add("Bir kategori seçilmelidir.");
            if (Ay < 1 || Ay > 12) hatalar.Add("Ay 1 ile 12 arasında olmalıdır.");
            if (Yil < 2000 || Yil > 2100) hatalar.Add("Yıl 2000 ile 2100 arasında olmalıdır.");
            if (AylikLimit <= 0) hatalar.Add("Aylık limit sıfırdan büyük olmalıdır.");
        }
    }

    /// <summary>Her ay belirli bir günde tekrarlanan gelir/gider tanımı (maaş, kira...).</summary>
    public class TekrarlayanIslem : TemelVarlik
    {
        public string Baslik { get; set; } = string.Empty;
        public string Tur { get; set; } = IslemTuru.Gider;
        public int KategoriId { get; set; }
        public int HesapId { get; set; }
        public OdemeYontemi OdemeYontemi { get; set; } = OdemeYontemi.BankaKarti;
        public decimal Tutar { get; set; }
        public int AyinGunu { get; set; } = 1;
        public bool AktifMi { get; set; } = true;

        public Kategori? Kategori { get; set; }
        public Hesap? Hesap { get; set; }
        public ICollection<Islem> OlusturulanIslemler { get; set; } = new List<Islem>();

        public override string VarlikAdi => "Sabit işlem";

        protected override void DogrulamaKurallariniUygula(List<string> hatalar)
        {
            ZorunluMetin(hatalar, Baslik, "Başlık", 60);
            GecerliTur(hatalar, Tur);
            if (Tutar <= 0) hatalar.Add("Tutar sıfırdan büyük olmalıdır.");
            if (KategoriId <= 0) hatalar.Add("Bir kategori seçilmelidir.");
            if (HesapId <= 0) hatalar.Add("Bir hesap seçilmelidir.");
            if (AyinGunu < 1 || AyinGunu > 28) hatalar.Add("Ayın günü 1 ile 28 arasında olmalıdır.");
        }

        /// <summary>Bu tanımdan verilen dönem için bir işlem nesnesi üretir.</summary>
        public Islem IslemOlustur(int ay, int yil) => new()
        {
            TekrarlayanIslemId = Id,
            Tur = Tur,
            KategoriId = KategoriId,
            HesapId = HesapId,
            OdemeYontemi = OdemeYontemi,
            Tutar = Tutar,
            Tarih = new DateTime(yil, ay, Math.Min(AyinGunu, DateTime.DaysInMonth(yil, ay))),
            Aciklama = $"[Sabit] {Baslik}"
        };
    }

    /// <summary>Belirli bir hedef için biriktirilen para.</summary>
    public class BirikimKumbarasi : TemelVarlik
    {
        public string Ad { get; set; } = string.Empty;
        public decimal MevcutTutar { get; set; }
        public decimal HedefTutar { get; set; }

        [NotMapped]
        public double TamamlanmaOrani => HedefTutar <= 0 ? 0 : Math.Min(100.0, (double)(MevcutTutar / HedefTutar * 100m));

        [NotMapped]
        public decimal KalanTutar => Math.Max(0m, HedefTutar - MevcutTutar);

        public override string VarlikAdi => "Kumbara";

        protected override void DogrulamaKurallariniUygula(List<string> hatalar)
        {
            ZorunluMetin(hatalar, Ad, "Kumbara adı", 50);
            if (HedefTutar <= 0) hatalar.Add("Hedef tutar sıfırdan büyük olmalıdır.");
            if (MevcutTutar < 0) hatalar.Add("Biriken tutar negatif olamaz.");
        }

        /// <summary>Kumbaraya para ekler (negatif tutar çekme anlamına gelir).</summary>
        public void ParaEkle(decimal tutar)
        {
            if (MevcutTutar + tutar < 0)
                throw new InvalidOperationException($"Kumbarada yalnızca {MevcutTutar:N2} ₺ var; bu kadar çekilemez.");
            MevcutTutar += tutar;
        }
    }
}
