using System;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KisiselFinansApp.Models;
using KisiselFinansApp.Models.Raporlar;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Her ay tekrarlanan (sabit) gelir/giderler: liste, ekleme formu ve "Bu Aya Aktar".</summary>
    public sealed class SabitlerSayfasi : SayfaTemeli
    {
        private readonly GridControl _izgara;
        private readonly GridView _gorunum;
        private readonly Kart _kartListe = new("Sabit Gelir ve Giderler");
        private readonly TextEdit _txtBaslik = new();
        private readonly SekmeSecici _tur = new(new[] { "Gider", "Gelir" }, new[] { Tema.Gider, Tema.Gelir }) { KartUzerinde = true };
        private readonly LookUpEdit _cmbKategori = EditorFabrikasi.KategoriSecici();
        private readonly LookUpEdit _cmbHesap = EditorFabrikasi.HesapSecici();
        private readonly ImageComboBoxEdit _cmbOdeme = EditorFabrikasi.OdemeSecici();
        private readonly SpinEdit _spnTutar = EditorFabrikasi.TutarKutusu();
        private readonly SpinEdit _spnGun = new();

        public SabitlerSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            (_izgara, _gorunum) = WebIzgara.Olustur();
            WebIzgara.Kolon(_gorunum, "Baslik", "Başlık", 160);
            var tur = WebIzgara.Kolon(_gorunum, "Tur", "Tür", 70);
            WebIzgara.HapKolonu(_gorunum, tur, v => Equals(v, IslemTuru.Gelir) ? Tema.Gelir : Tema.Gider);
            WebIzgara.NoktaliKolon(_gorunum, WebIzgara.Kolon(_gorunum, "Kategori", "Kategori", 130));
            WebIzgara.Kolon(_gorunum, "Hesap", "Hesap", 110);
            var gun = WebIzgara.Kolon(_gorunum, "AyinGunu", "Ayın Günü", 80);
            _gorunum.CustomColumnDisplayText += (_, e) =>
            {
                if (e.Column == gun) e.DisplayText = $"{e.Value}. gün";
            };
            var aktif = WebIzgara.Kolon(_gorunum, "AktifMi", "Durum", 70);
            WebIzgara.HapKolonu(_gorunum, aktif, v => v is true ? Tema.Gelir : Tema.IkincilMetin);
            _gorunum.CustomColumnDisplayText += (_, e) =>
            {
                if (e.Column == aktif) e.DisplayText = e.Value is true ? "Aktif" : "Pasif";
            };
            WebIzgara.IsaretliTutar(_gorunum, WebIzgara.ParaKolonu(_gorunum, "Tutar", "Tutar", 110));

            var btnAktar = new RenkliButon("Bu Aya Aktar", Tema.Renk("#7C3AED"), Tema.Renk("#EC4899"), SvgIkonlar.BeyazTekrar) { Margin = new Padding(Tema.S(8), Tema.S(2), 0, 0) };
            btnAktar.Click += (_, _) => Aktar();
            var aciklama = Etiket("Sabitler her ay otomatik olarak işleme dönüştürülebilir. Aynı ay için iki kez aktarılmaz.", 9.5f);
            aciklama.Dock = DockStyle.Fill;
            aciklama.Padding = new Padding(Tema.S(14), Tema.S(12), 0, 0);
            var arac = Tema.ZeminUygula(new Panel { Dock = DockStyle.Top, Height = Tema.S(50) });
            btnAktar.Dock = DockStyle.Left;
            arac.Controls.Add(aciklama);
            arac.Controls.Add(btnAktar);

            _kartListe.Controls.Add(_izgara);

            _txtBaslik.Properties.NullValuePrompt = "Ör. Kira, Spor salonu, Burs";
            _txtBaslik.Properties.MaxLength = 80;
            EditorYazisi(_txtBaslik);
            _spnGun.Properties.MinValue = 1;
            _spnGun.Properties.MaxValue = 28;
            _spnGun.Properties.IsFloatValue = false;
            _spnGun.Value = Math.Min(28, DateTime.Today.Day);
            EditorYazisi(_spnGun);
            _tur.SecimDegisti += (_, _) => KategorileriDoldur();

            var btnKaydet = new RenkliButon("Sabit Ekle", Tema.Vurgu1, Tema.Vurgu2, SvgIkonlar.BeyazArti) { KartUzerinde = true, Margin = new Padding(0, Tema.S(10), 0, 0) };
            btnKaydet.Click += (_, _) => Ekle();

            var form = FormAkisi();
            AlanEkle(form, "Başlık", _txtBaslik);
            AlanEkle(form, "Tür", _tur);
            AlanEkle(form, "Kategori", _cmbKategori);
            AlanEkle(form, "Hesap", _cmbHesap);
            AlanEkle(form, "Ödeme yöntemi", _cmbOdeme);
            AlanEkle(form, "Tutar (₺)", _spnTutar);
            AlanEkle(form, "Ayın kaçında? (1-28)", _spnGun);
            form.Controls.Add(btnKaydet);
            var kartForm = new Kart("Yeni Sabit İşlem");
            kartForm.Controls.Add(form);

            var kok = Izgara(2, 1);
            kok.MinimumSize = new System.Drawing.Size(Tema.S(800), Tema.S(600));
            kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
            kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            kok.Controls.Add(_kartListe, 0, 0);
            kok.Controls.Add(kartForm, 1, 0);
            Govde.Controls.Add(kok);
            Govde.Controls.Add(arac);
        }

        public override string Baslik => "Sabit İşlemler";
        public override string AltBaslik => "Maaş, kira, abonelik gibi her ay tekrarlanan kalemler";

        public override void Yenile()
        {
            _izgara.DataSource = Baglam.Finans.SabitleriGetir();
            EditorFabrikasi.HesaplariDoldur(_cmbHesap, Baglam.Finans);
            KategorileriDoldur();
        }

        private string SeciliTur => _tur.SeciliIndeks == 1 ? IslemTuru.Gelir : IslemTuru.Gider;

        private void KategorileriDoldur() =>
            Baglam.Guvenli(() => EditorFabrikasi.KategorileriDoldur(_cmbKategori, Baglam.Finans, SeciliTur));

        private void Ekle()
        {
            var sabit = new TekrarlayanIslem
            {
                Baslik = _txtBaslik.Text,
                Tur = SeciliTur,
                KategoriId = _cmbKategori.EditValue as int? ?? 0,
                HesapId = _cmbHesap.EditValue as int? ?? 0,
                OdemeYontemi = _cmbOdeme.EditValue is OdemeYontemi o ? o : OdemeYontemi.BankaKarti,
                Tutar = _spnTutar.Value,
                AyinGunu = Convert.ToInt32(_spnGun.Value)
            };
            if (!Baglam.Guvenli(() => Baglam.Finans.SabitEkle(sabit))) return;
            _txtBaslik.Text = string.Empty;
            _spnTutar.Value = 0;
            Baglam.VeriDegistiBildir();
            Baglam.Bildir("Sabit işlem eklendi", $"{sabit.Baslik} • her ayın {sabit.AyinGunu}. günü");
        }

        private void Aktar()
        {
            int adet = 0;
            if (!Baglam.Guvenli(() => adet = Baglam.Finans.TekrarlayanlariOlustur(Baglam.Ay, Baglam.Yil))) return;
            if (adet > 0) Baglam.VeriDegistiBildir();
            Baglam.Bildir("Sabit işlemler", adet == 0
                ? $"{Baglam.DonemAdi} için aktarılacak yeni sabit işlem yok."
                : $"{adet} sabit işlem {Baglam.DonemAdi} dönemine aktarıldı.", adet == 0 ? BildirimTuru.Bilgi : BildirimTuru.Basari);
        }
    }

    /// <summary>İşlem penceresi ve sabitler formunda ortak kullanılan editörleri üretir.</summary>
    internal static class EditorFabrikasi
    {
        public static LookUpEdit KategoriSecici()
        {
            var c = new LookUpEdit();
            c.Properties.DisplayMember = nameof(Kategori.Ad);
            c.Properties.ValueMember = nameof(Kategori.Id);
            c.Properties.Columns.Add(new LookUpColumnInfo(nameof(Kategori.Ad), "Kategori"));
            c.Properties.ShowHeader = false;
            c.Properties.NullText = "Kategori seçin";
            Yazi(c);
            return c;
        }

        public static LookUpEdit HesapSecici()
        {
            var c = new LookUpEdit();
            c.Properties.DisplayMember = nameof(HesapOzeti.TamAd);
            c.Properties.ValueMember = nameof(HesapOzeti.Id);
            c.Properties.Columns.Add(new LookUpColumnInfo(nameof(HesapOzeti.TamAd), "Hesap"));
            c.Properties.Columns.Add(new LookUpColumnInfo(nameof(HesapOzeti.Bakiye), "Bakiye") { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" });
            c.Properties.ShowHeader = false;
            c.Properties.NullText = "Hesap seçin";
            Yazi(c);
            return c;
        }

        public static TextEdit SifreKutusu()
        {
            var t = new TextEdit();
            t.Properties.UseSystemPasswordChar = true;
            t.Properties.MaxLength = 128;
            Yazi(t);
            return t;
        }

        public static ImageComboBoxEdit OdemeSecici()
        {
            var c = new ImageComboBoxEdit();
            foreach (OdemeYontemi o in Enum.GetValues<OdemeYontemi>())
                c.Properties.Items.Add(new ImageComboBoxItem(WebIzgara.OdemeAdi(o), o));
            c.EditValue = OdemeYontemi.BankaKarti;
            Yazi(c);
            return c;
        }

        public static SpinEdit TutarKutusu()
        {
            var s = new SpinEdit();
            s.Properties.MinValue = 0;
            s.Properties.MaxValue = 100_000_000;
            s.Properties.EditMask = "n2";
            s.Properties.Increment = 50;
            Yazi(s);
            return s;
        }

        public static void KategorileriDoldur(LookUpEdit c, Services.IFinansServisi finans, string tur, int? tercih = null)
        {
            var liste = finans.KategorileriGetir(tur);
            int? onceki = tercih ?? c.EditValue as int?;
            c.Properties.DataSource = liste;
            c.EditValue = onceki.HasValue && liste.Any(k => k.Id == onceki.Value) ? onceki.Value : liste.FirstOrDefault()?.Id;
        }

        public static void HesaplariDoldur(LookUpEdit c, Services.IFinansServisi finans, int? tercih = null)
        {
            var liste = finans.HesaplariGetir();
            int? onceki = tercih ?? c.EditValue as int?;
            c.Properties.DataSource = liste;
            c.EditValue = onceki.HasValue && liste.Any(h => h.Id == onceki.Value) ? onceki.Value : liste.FirstOrDefault()?.Id;
        }

        private static void Yazi(BaseEdit e)
        {
            e.Properties.Appearance.Font = Tema.Yazi(10f);
            e.Properties.Appearance.Options.UseFont = true;
        }
    }
}
