using System;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using KisiselFinansApp.Models;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Kategori bazlı aylık bütçe limitleri, harcama dağılımı ve kategori tanımları.</summary>
    public sealed class ButceSayfasi : SayfaTemeli
    {
        private readonly IlerlemeListesi _limitler = new() { BosMetin = "Henüz bütçe limiti yok. Sağdaki formdan ekleyebilirsin." };
        private readonly IlerlemeListesi _dagilim = new() { BosMetin = "Bu dönemde gider yok", SatirYuksekligi = 48 };
        private readonly Kart _kartLimit = new("Bütçe Limitleri");
        private readonly Kart _kartDagilim = new("Kategorilere Göre Harcama");
        private readonly LookUpEdit _cmbKategori = new();
        private readonly SpinEdit _spnLimit = new();
        private readonly TextEdit _txtYeniKategori = new();
        private readonly RadioGroup _rgTur = new();

        public ButceSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            _kartLimit.Controls.Add(_limitler);
            _kartDagilim.Controls.Add(_dagilim);

            // Limit formu
            _cmbKategori.Properties.DisplayMember = nameof(Kategori.Ad);
            _cmbKategori.Properties.ValueMember = nameof(Kategori.Id);
            _cmbKategori.Properties.Columns.Add(new LookUpColumnInfo(nameof(Kategori.Ad), "Kategori"));
            _cmbKategori.Properties.ShowHeader = false;
            _cmbKategori.Properties.NullText = "Gider kategorisi seçin";
            _spnLimit.Properties.MinValue = 0;
            _spnLimit.Properties.MaxValue = 100_000_000;
            _spnLimit.Properties.EditMask = "n2";
            _spnLimit.Properties.Increment = 500;
            EditorYazisi(_cmbKategori);
            EditorYazisi(_spnLimit);
            var btnLimit = new RenkliButon("Limiti Kaydet", Tema.Vurgu1, Tema.Vurgu2, SvgIkonlar.BeyazKaydet) { KartUzerinde = true, Margin = new Padding(0, Tema.S(10), 0, 0) };
            btnLimit.Click += (_, _) => LimitKaydet();

            var formLimit = FormAkisi();
            AlanEkle(formLimit, "Kategori", _cmbKategori);
            AlanEkle(formLimit, "Aylık limit (₺)", _spnLimit);
            formLimit.Controls.Add(btnLimit);
            var kartFormLimit = new Kart("Limit Belirle");
            kartFormLimit.Controls.Add(formLimit);

            // Kategori formu
            _txtYeniKategori.Properties.NullValuePrompt = "Ör. Spor, Hediye, Freelance...";
            _txtYeniKategori.Properties.MaxLength = 60;
            _rgTur.Properties.Items.Add(new RadioGroupItem(IslemTuru.Gider, "Gider"));
            _rgTur.Properties.Items.Add(new RadioGroupItem(IslemTuru.Gelir, "Gelir"));
            _rgTur.Properties.Columns = 2;
            _rgTur.EditValue = IslemTuru.Gider;
            _rgTur.Height = Tema.S(32);
            _rgTur.Properties.Appearance.BackColor = System.Drawing.Color.Transparent;
            _rgTur.Properties.Appearance.Options.UseBackColor = true;
            _rgTur.Properties.BorderStyle = BorderStyles.NoBorder;
            EditorYazisi(_txtYeniKategori);
            var btnKategori = new RenkliButon("Kategori Ekle", Tema.Renk("#059669"), Tema.Renk("#34D399"), SvgIkonlar.BeyazArti) { KartUzerinde = true, Margin = new Padding(0, Tema.S(10), 0, 0) };
            btnKategori.Click += (_, _) => KategoriEkle();

            var formKategori = FormAkisi();
            AlanEkle(formKategori, "Kategori adı", _txtYeniKategori);
            AlanEkle(formKategori, "Tür", _rgTur);
            formKategori.Controls.Add(btnKategori);
            var kartFormKategori = new Kart("Yeni Kategori");
            kartFormKategori.Controls.Add(formKategori);

            var sag = Izgara(1, 2);
            sag.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            sag.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            sag.Controls.Add(kartFormLimit, 0, 0);
            sag.Controls.Add(kartFormKategori, 0, 1);

            var sol = Izgara(1, 2);
            sol.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            sol.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            sol.Controls.Add(_kartLimit, 0, 0);
            sol.Controls.Add(_kartDagilim, 0, 1);

            var kok = Izgara(2, 1);
            kok.MinimumSize = new System.Drawing.Size(Tema.S(800), Tema.S(640));
            kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
            kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
            kok.Controls.Add(sol, 0, 0);
            kok.Controls.Add(sag, 1, 0);
            Govde.Controls.Add(kok);
        }

        public override string Baslik => "Bütçe";
        public override string AltBaslik => "Kategori limitlerini belirle, harcamanı takip et";

        public override void Yenile()
        {
            var ozet = Baglam.Rapor.AylikOzetHazirla(Baglam.Ay, Baglam.Yil);
            _limitler.Satirlar = ozet.ButceDurumu
                .Select(b => new IlerlemeSatiri(b.Kategori, b.Harcanan, b.Limit,
                    $"{b.Harcanan:N0} / {b.Limit:N0} ₺  •  {b.Seviye}  •  Kalan {b.Kalan:N0} ₺"))
                .ToList();
            _kartLimit.Baslik = $"Bütçe Limitleri — {Baglam.DonemAdi}";
            _kartLimit.SagBilgi = "Yeşil: normal  •  Turuncu: %75+  •  Kırmızı: %90+";
            _kartLimit.Invalidate();

            decimal enBuyuk = ozet.KategoriDagilimi.Select(k => k.Tutar).DefaultIfEmpty(0).Max();
            _dagilim.Satirlar = ozet.KategoriDagilimi
                .Select(k => new IlerlemeSatiri(k.Kategori, k.Tutar, enBuyuk, $"{k.Tutar:N2} ₺  •  %{k.Pay:0.0}", Tema.AdaGoreRenk(k.Kategori)))
                .ToList();

            object? onceki = _cmbKategori.EditValue;
            var giderler = Baglam.Finans.KategorileriGetir(IslemTuru.Gider);
            _cmbKategori.Properties.DataSource = giderler;
            _cmbKategori.EditValue = onceki is int id && giderler.Any(k => k.Id == id) ? id : giderler.FirstOrDefault()?.Id;
        }

        private void LimitKaydet()
        {
            if (_cmbKategori.GetSelectedDataRow() is not Kategori kategori)
            {
                XtraMessageBox.Show(Baglam.AnaForm, "Limit için bir gider kategorisi seçin.", "Bütçe", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            decimal limit = _spnLimit.Value;
            if (!Baglam.Guvenli(() => Baglam.Finans.LimitKaydet(kategori.Id, Baglam.Ay, Baglam.Yil, limit))) return;
            Baglam.VeriDegistiBildir();
            Baglam.Bildir("Limit kaydedildi", $"{kategori.Ad}: {Baglam.DonemAdi} itibarıyla aylık {limit:N2} ₺");
        }

        private void KategoriEkle()
        {
            string tur = _rgTur.EditValue?.ToString() ?? IslemTuru.Gider;
            Kategori? yeni = null;
            if (!Baglam.Guvenli(() => yeni = Baglam.Finans.KategoriEkle(_txtYeniKategori.Text, tur))) return;
            _txtYeniKategori.Text = string.Empty;
            Baglam.VeriDegistiBildir();
            Baglam.Bildir("Kategori eklendi", $"\"{yeni!.Ad}\" ({tur.ToLowerInvariant()})");
        }
    }
}
