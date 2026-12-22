using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using KisiselFinansApp.Models;
using KisiselFinansApp.UI.Bilesenler;
using KisiselFinansApp.UI.Sayfalar;

namespace KisiselFinansApp.UI
{
    /// <summary>İşlem ekleme / düzenleme penceresi. Düzenleme modunda silme düğmesi de gösterilir.</summary>
    public sealed class IslemDialogu : XtraForm
    {
        private readonly UygulamaBaglami _baglam;
        private readonly int? _islemId;

        private readonly SekmeSecici _tur = new(new[] { "Gider", "Gelir" }, new[] { Tema.Gider, Tema.Gelir }) { KartUzerinde = true };
        private readonly SpinEdit _spnTutar = EditorFabrikasi.TutarKutusu();
        private readonly LookUpEdit _cmbKategori = EditorFabrikasi.KategoriSecici();
        private readonly LookUpEdit _cmbHesap = EditorFabrikasi.HesapSecici();
        private readonly ImageComboBoxEdit _cmbOdeme = EditorFabrikasi.OdemeSecici();
        private readonly DateEdit _dtTarih = new();
        private readonly TextEdit _txtNot = new();
        private readonly CheckEdit _chkTaksit = new();
        private readonly SpinEdit _spnTaksit = new();

        public IslemDialogu(UygulamaBaglami baglam, int? islemId)
        {
            _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
            _islemId = islemId;

            Text = islemId.HasValue ? "İşlemi Düzenle" : "Yeni İşlem";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(Tema.S(460), Tema.S(640));
            KeyPreview = true;

            ArayuzuKur();
            VerileriYukle();
            KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
            };
        }

        private void ArayuzuKur()
        {
            var baslik = new BaslikSeridi(_islemId.HasValue ? $"İşlemi Düzenle  #{_islemId}" : "Yeni İşlem Ekle",
                _islemId.HasValue ? "Bilgileri güncelle ve kaydet" : "Gelir veya giderini birkaç saniyede kaydet")
            { Dock = DockStyle.Top, Height = Tema.S(86) };

            _spnTutar.Properties.Appearance.Font = Tema.Yazi(16f, FontStyle.Bold);
            _spnTutar.Properties.AutoHeight = false;
            _spnTutar.Height = Tema.S(44);
            _dtTarih.Properties.Appearance.Font = Tema.Yazi(10f);
            _dtTarih.Properties.Appearance.Options.UseFont = true;
            _dtTarih.DateTime = _baglam.Ay == DateTime.Today.Month && _baglam.Yil == DateTime.Today.Year ? DateTime.Today : _baglam.DonemBasi;
            _txtNot.Properties.MaxLength = 250;
            _txtNot.Properties.NullValuePrompt = "İsteğe bağlı not (ör. market alışverişi)";
            _txtNot.Properties.Appearance.Font = Tema.Yazi(10f);
            _txtNot.Properties.Appearance.Options.UseFont = true;
            _chkTaksit.Text = "Taksitli alışveriş (kredi kartı)";
            _chkTaksit.Properties.Appearance.Font = Tema.Yazi(10f);
            _chkTaksit.Properties.Appearance.Options.UseFont = true;
            _chkTaksit.CheckedChanged += (_, _) => _spnTaksit.Enabled = _chkTaksit.Checked;
            _spnTaksit.Properties.MinValue = 2;
            _spnTaksit.Properties.MaxValue = 36;
            _spnTaksit.Properties.IsFloatValue = false;
            _spnTaksit.Value = 3;
            _spnTaksit.Enabled = false;
            _spnTaksit.Properties.Appearance.Font = Tema.Yazi(10f);
            _spnTaksit.Properties.Appearance.Options.UseFont = true;
            _tur.SecimDegisti += (_, _) =>
            {
                _baglam.Guvenli(() => EditorFabrikasi.KategorileriDoldur(_cmbKategori, _baglam.Finans, SeciliTur));
                _chkTaksit.Enabled = SeciliTur == IslemTuru.Gider;
                if (!_chkTaksit.Enabled) _chkTaksit.Checked = false;
            };

            var akis = Tema.ZeminUygula(new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(Tema.S(24), Tema.S(14), Tema.S(24), 0)
            }, kart: true);
            int w = ClientSize.Width - Tema.S(48) - SystemInformation.VerticalScrollBarWidth;
            void Alan(string etiket, Control c)
            {
                var l = new LabelControl { Text = etiket, Width = w, AutoSizeMode = LabelAutoSizeMode.None, Height = Tema.S(24), Margin = new Padding(0, Tema.S(4), 0, 0) };
                l.Appearance.Font = Tema.KalinYazi(9f);
                l.Appearance.ForeColor = Tema.IkincilMetin;
                l.Appearance.Options.UseFont = l.Appearance.Options.UseForeColor = true;
                c.Width = w;
                c.Margin = new Padding(0, 0, 0, Tema.S(4));
                akis.Controls.Add(l);
                akis.Controls.Add(c);
            }
            Alan("Tür", _tur);
            Alan("Tutar (₺)", _spnTutar);
            Alan("Kategori", _cmbKategori);
            Alan("Hesap", _cmbHesap);
            Alan("Ödeme yöntemi", _cmbOdeme);
            Alan("Tarih", _dtTarih);
            Alan("Not", _txtNot);
            _chkTaksit.Width = w;
            _chkTaksit.Margin = new Padding(0, Tema.S(8), 0, Tema.S(2));
            akis.Controls.Add(_chkTaksit);
            Alan("Taksit sayısı", _spnTaksit);

            // Alt düğmeler
            var alt = Tema.ZeminUygula(new Panel { Dock = DockStyle.Bottom, Height = Tema.S(70), Padding = new Padding(Tema.S(24), Tema.S(14), Tema.S(24), Tema.S(18)) }, kart: true);
            var btnKaydet = new RenkliButon(_islemId.HasValue ? "Güncelle" : "Kaydet", Tema.Vurgu1, Tema.Vurgu2, SvgIkonlar.BeyazKaydet) { Dock = DockStyle.Right, KartUzerinde = true };
            btnKaydet.Click += (_, _) => Kaydet();
            var btnIptal = new SimpleButton { Text = "Vazgeç", Dock = DockStyle.Right, Width = Tema.S(100) };
            btnIptal.Click += (_, _) => Close();
            alt.Controls.Add(btnIptal);
            alt.Controls.Add(Tema.ZeminUygula(new Panel { Dock = DockStyle.Right, Width = Tema.S(10) }, kart: true));
            alt.Controls.Add(btnKaydet);
            if (_islemId.HasValue)
            {
                var btnSil = new RenkliButon("Sil", Tema.Renk("#E11D48"), Tema.Renk("#FB7185"), SvgIkonlar.BeyazCop) { Dock = DockStyle.Left, KartUzerinde = true };
                btnSil.Click += (_, _) => Sil();
                alt.Controls.Add(btnSil);
            }

            Controls.Add(akis);
            Controls.Add(alt);
            Controls.Add(baslik);
            Tema.ZeminUygula(this, kart: true);
        }

        private string SeciliTur => _tur.SeciliIndeks == 1 ? IslemTuru.Gelir : IslemTuru.Gider;

        private void VerileriYukle()
        {
            _baglam.Guvenli(() =>
            {
                if (_islemId is int id)
                {
                    var islem = _baglam.Finans.IslemGetir(id);
                    _tur.SeciliIndeks = islem.Tur == IslemTuru.Gelir ? 1 : 0;
                    EditorFabrikasi.KategorileriDoldur(_cmbKategori, _baglam.Finans, islem.Tur, islem.KategoriId);
                    EditorFabrikasi.HesaplariDoldur(_cmbHesap, _baglam.Finans, islem.HesapId);
                    _cmbOdeme.EditValue = islem.OdemeYontemi;
                    _spnTutar.Value = islem.Tutar;
                    _dtTarih.DateTime = islem.Tarih;
                    _txtNot.Text = islem.Aciklama;
                    _chkTaksit.Checked = islem.TaksitSayisi > 1;
                    _spnTaksit.Value = Math.Max(2, islem.TaksitSayisi);
                }
                else
                {
                    // Son kullanılan hesap/kategori/ödeme yöntemi önerilir.
                    var son = _baglam.Finans.SonIslemiGetir();
                    if (son != null) _tur.SeciliIndeks = son.Tur == IslemTuru.Gelir ? 1 : 0;
                    EditorFabrikasi.KategorileriDoldur(_cmbKategori, _baglam.Finans, SeciliTur, son?.KategoriId);
                    EditorFabrikasi.HesaplariDoldur(_cmbHesap, _baglam.Finans, son?.HesapId);
                    if (son != null) _cmbOdeme.EditValue = son.OdemeYontemi;
                }
            });
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _spnTutar.Focus();
            _spnTutar.SelectAll();
        }

        private void Kaydet()
        {
            var islem = new Islem
            {
                Tur = SeciliTur,
                KategoriId = _cmbKategori.EditValue as int? ?? 0,
                HesapId = _cmbHesap.EditValue as int? ?? 0,
                OdemeYontemi = _cmbOdeme.EditValue is OdemeYontemi o ? o : OdemeYontemi.BankaKarti,
                Tutar = _spnTutar.Value,
                Tarih = _dtTarih.DateTime.Date,
                Aciklama = _txtNot.Text,
                TaksitSayisi = _chkTaksit.Checked ? Convert.ToInt32(_spnTaksit.Value) : 1
            };

            bool basarili = _baglam.Guvenli(() =>
            {
                if (_islemId is int id)
                {
                    islem.Id = id;
                    _baglam.Finans.IslemGuncelle(islem);
                }
                else
                {
                    islem.Id = _baglam.Finans.IslemEkle(islem);
                }
            });
            if (!basarili) return;

            string kategori = _cmbKategori.Text;
            _baglam.Bildir(_islemId.HasValue ? "İşlem güncellendi" : "İşlem eklendi",
                $"{kategori} • {(islem.Tur == IslemTuru.Gelir ? "+" : "−")}{islem.Tutar:N2} ₺");
            DialogResult = DialogResult.OK;
            Close();
        }

        private void Sil()
        {
            if (_islemId is not int id) return;
            if (XtraMessageBox.Show(this, "Bu işlem kalıcı olarak silinsin mi?", "İşlemi Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            if (!_baglam.Guvenli(() => _baglam.Finans.IslemSil(id))) return;
            _baglam.Bildir("İşlem silindi", $"#{id} numaralı kayıt kaldırıldı.", BildirimTuru.Bilgi);
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>Pencerenin üstündeki gradyan başlık şeridi.</summary>
        private sealed class BaslikSeridi : CizimKontrolu
        {
            private readonly string _baslik;
            private readonly string _alt;

            public BaslikSeridi(string baslik, string alt)
            {
                _baslik = baslik;
                _alt = alt;
            }

            protected override void Ciz(Graphics g)
            {
                using (var f = new LinearGradientBrush(ClientRectangle, Tema.Renk("#4F46E5"), Tema.Renk("#EC4899"), 0f))
                    g.FillRectangle(f, ClientRectangle);
                using (var d = new SolidBrush(Color.FromArgb(28, Color.White)))
                {
                    g.FillEllipse(d, Width - Tema.S(150), -Tema.S(60), Tema.S(180), Tema.S(180));
                    g.FillEllipse(d, Width - Tema.S(250), Tema.S(40), Tema.S(90), Tema.S(90));
                }
                using var b = Tema.Yazi(15f, FontStyle.Bold);
                using var a = Tema.Yazi(9.5f);
                MetinYaz(g, _baslik, b, Color.White, new RectangleF(Tema.S(24), Tema.S(14), Width - Tema.S(48), Tema.S(32)));
                MetinYaz(g, _alt, a, Color.FromArgb(225, Color.White), new RectangleF(Tema.S(24), Tema.S(48), Width - Tema.S(48), Tema.S(22)));
            }
        }
    }
}
