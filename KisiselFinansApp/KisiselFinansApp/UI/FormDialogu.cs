using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using KisiselFinansApp.Models;
using KisiselFinansApp.UI.Bilesenler;
using KisiselFinansApp.UI.Sayfalar;

namespace KisiselFinansApp.UI
{
    /// <summary>Etiket + editör çiftlerinden oluşan küçük pencerelerin ortak temeli.</summary>
    public abstract class FormDialogu : XtraForm
    {
        private readonly FlowLayoutPanel _akis;
        private readonly Panel _alt;

        protected FormDialogu(UygulamaBaglami baglam, string baslik, int yukseklik)
        {
            Baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
            Text = baslik;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(Tema.S(440), Tema.S(yukseklik));
            Tema.ZeminUygula(this, kart: true);

            _akis = Tema.ZeminUygula(new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(Tema.S(24), Tema.S(14), Tema.S(24), 0)
            }, kart: true);
            _alt = Tema.ZeminUygula(new Panel { Dock = DockStyle.Bottom, Height = Tema.S(70), Padding = new Padding(Tema.S(24), Tema.S(14), Tema.S(24), Tema.S(18)) }, kart: true);

            var btnKaydet = new RenkliButon("Kaydet", Tema.Vurgu1, Tema.Vurgu2, SvgIkonlar.BeyazKaydet) { Dock = DockStyle.Right, KartUzerinde = true };
            btnKaydet.Click += (_, _) => Bitir(Kaydet);
            _alt.Controls.Add(btnKaydet);
            Controls.Add(_akis);
            Controls.Add(_alt);
        }

        protected UygulamaBaglami Baglam { get; }

        protected abstract void Kaydet();

        /// <summary>Eylem hatasız biterse pencereyi onaylayarak kapatır.</summary>
        protected void Bitir(Action eylem)
        {
            if (Baglam.Guvenli(eylem)) DialogResult = DialogResult.OK;
        }

        protected void Alan(string etiket, Control editor)
        {
            int genislik = ClientSize.Width - Tema.S(48);
            var l = new LabelControl { Text = etiket, AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(genislik, Tema.S(24)), Margin = new Padding(0, Tema.S(4), 0, 0) };
            l.Appearance.Font = Tema.KalinYazi(9f);
            l.Appearance.ForeColor = Tema.IkincilMetin;
            l.Appearance.Options.UseFont = l.Appearance.Options.UseForeColor = true;
            if (editor is BaseEdit e)
            {
                e.Properties.Appearance.Font = Tema.Yazi(10f);
                e.Properties.Appearance.Options.UseFont = true;
            }
            editor.Width = genislik;
            editor.Margin = new Padding(0, 0, 0, Tema.S(4));
            editor.AccessibleName = etiket;
            _akis.Controls.Add(l);
            _akis.Controls.Add(editor);
        }

        protected void SolButon(RenkliButon btn)
        {
            btn.Dock = DockStyle.Left;
            btn.KartUzerinde = true;
            _alt.Controls.Add(btn);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    /// <summary>Banka kartı / hesap ekleme ve düzenleme penceresi.</summary>
    public sealed class HesapDialogu : FormDialogu
    {
        private static readonly string[] Bankalar =
        {
            "Akbank", "Albaraka Türk", "DenizBank", "Enpara", "Garanti BBVA", "Halkbank", "ING", "İş Bankası",
            "Kuveyt Türk", "QNB", "TEB", "VakıfBank", "Yapı Kredi", "Ziraat Bankası"
        };

        private readonly int _hesapId;
        private readonly ComboBoxEdit _cmbBanka = new();
        private readonly TextEdit _txtAd = new();
        private readonly ImageComboBoxEdit _cmbTip = new();
        private readonly SpinEdit _spnAcilis = EditorFabrikasi.TutarKutusu();
        private readonly SpinEdit _spnLimit = EditorFabrikasi.TutarKutusu();

        public HesapDialogu(UygulamaBaglami baglam, int? hesapId)
            : base(baglam, hesapId.HasValue ? "Kartı / Hesabı Düzenle" : "Yeni Kart / Hesap", 430)
        {
            _hesapId = hesapId ?? 0;
            _cmbBanka.Properties.Items.AddRange(Bankalar);
            _cmbBanka.Properties.MaxLength = 50;
            _cmbBanka.Properties.NullValuePrompt = "Listeden seç veya yaz (nakit için boş bırak)";
            _txtAd.Properties.MaxLength = 50;
            _txtAd.Properties.NullValuePrompt = "ör. Ziraat maaş kartı";
            foreach (var tip in Enum.GetValues<HesapTipi>())
                _cmbTip.Properties.Items.Add(new ImageComboBoxItem(HesapKarti.TipAdi(tip), tip));
            _cmbTip.EditValue = HesapTipi.BankaKarti;
            _cmbTip.EditValueChanged += (_, _) => LimitDurumu();
            _spnAcilis.Properties.MinValue = -100_000_000;

            Alan("Banka", _cmbBanka);
            Alan("Kart / hesap adı", _txtAd);
            Alan("Tür", _cmbTip);
            Alan("Açılış bakiyesi (₺) — kredi kartında mevcut borcu eksi gir", _spnAcilis);
            Alan("Kredi kartı limiti (₺)", _spnLimit);

            if (hesapId is int id)
            {
                Baglam.Guvenli(() =>
                {
                    var h = Baglam.Finans.HesapGetir(id);
                    _cmbBanka.Text = h.Banka;
                    _txtAd.Text = h.Ad;
                    _cmbTip.EditValue = h.Tip;
                    _spnAcilis.Value = h.AcilisBakiyesi;
                    _spnLimit.Value = h.KartLimiti;
                });
                var btnSil = new RenkliButon("Sil", Tema.Renk("#E11D48"), Tema.Renk("#FB7185"), SvgIkonlar.BeyazCop);
                btnSil.Click += (_, _) =>
                {
                    if (XtraMessageBox.Show(this, $"\"{_txtAd.Text}\" kalıcı olarak silinsin mi?", "Kartı Sil",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        Bitir(() => Baglam.Finans.HesapSil(id));
                };
                SolButon(btnSil);
            }
            LimitDurumu();
        }

        private void LimitDurumu() => _spnLimit.Enabled = Equals(_cmbTip.EditValue, HesapTipi.KrediKarti);

        protected override void Kaydet() => Baglam.Finans.HesapKaydet(new Hesap
        {
            Id = _hesapId,
            Banka = _cmbBanka.Text,
            Ad = _txtAd.Text,
            Tip = (HesapTipi)_cmbTip.EditValue,
            AcilisBakiyesi = _spnAcilis.Value,
            KartLimiti = _spnLimit.Value
        });
    }

    /// <summary>Giriş şifresini değiştirme penceresi.</summary>
    public sealed class SifreDialogu : FormDialogu
    {
        private readonly TextEdit _txtEski = EditorFabrikasi.SifreKutusu();
        private readonly TextEdit _txtYeni = EditorFabrikasi.SifreKutusu();
        private readonly TextEdit _txtTekrar = EditorFabrikasi.SifreKutusu();

        public SifreDialogu(UygulamaBaglami baglam) : base(baglam, "Şifre Değiştir", 300)
        {
            Alan("Mevcut şifre", _txtEski);
            Alan("Yeni şifre", _txtYeni);
            Alan("Yeni şifre (tekrar)", _txtTekrar);
        }

        protected override void Kaydet()
        {
            if (_txtYeni.Text != _txtTekrar.Text)
                throw new InvalidOperationException("Yeni şifreler birbiriyle aynı değil.");
            Baglam.Kimlik.SifreDegistir(_txtEski.Text, _txtYeni.Text);
        }
    }
}
