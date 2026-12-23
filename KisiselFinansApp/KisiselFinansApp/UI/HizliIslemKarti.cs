using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using KisiselFinansApp.Models;
using KisiselFinansApp.Models.Raporlar;
using KisiselFinansApp.UI.Bilesenler;
using KisiselFinansApp.UI.Sayfalar;

namespace KisiselFinansApp.UI
{
    /// <summary>
    /// Pencere açmadan, tek satırda harcama/gelir girişi. Ödeme yöntemi seçilen karttan anlaşılır;
    /// taksit gibi ayrıntılar için <see cref="IslemDialogu"/> kullanılır.
    /// </summary>
    public sealed class HizliIslemKarti : Kart
    {
        /// <summary>Kenar boşlukları dahil, sayfada ayrılması gereken yükseklik.</summary>
        public static int ToplamYukseklik => Tema.S(160);

        private readonly UygulamaBaglami _baglam;
        private readonly SekmeSecici _tur = new(new[] { "Harcama", "Gelir" }, new[] { Tema.Gider, Tema.Gelir }) { KartUzerinde = true };
        private readonly SpinEdit _spnTutar = EditorFabrikasi.TutarKutusu();
        private readonly LookUpEdit _cmbKategori = EditorFabrikasi.KategoriSecici();
        private readonly LookUpEdit _cmbHesap = EditorFabrikasi.HesapSecici();
        private readonly DateEdit _dtTarih = new();
        private readonly TextEdit _txtNot = new();
        private readonly LabelControl _lblKategori;
        private readonly LabelControl _lblHesap;
        private bool _dolduruluyor;
        private (int Ay, int Yil) _donem;

        /// <summary>Kullanıcı formda başka bir kart seçtiğinde bildirilir.</summary>
        public event EventHandler<int>? HesapSecildi;

        public HizliIslemKarti(UygulamaBaglami baglam) : base("Harcama Ekle")
        {
            _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));

            var izgara = Tema.ZeminUygula(new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 2, Margin = Padding.Empty }, kart: true);
            foreach (float yuzde in new[] { 16f, 20f, 23f, 18f, 23f })
                izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, yuzde));
            izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Tema.S(124)));
            izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(24)));
            izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            LabelControl Alan(int sutun, string etiket, BaseEdit editor)
            {
                var l = new LabelControl { Text = etiket, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Margin = Padding.Empty };
                l.Appearance.Font = Tema.KalinYazi(9f);
                l.Appearance.ForeColor = Tema.IkincilMetin;
                l.Appearance.Options.UseFont = l.Appearance.Options.UseForeColor = true;
                Tema.Degisti += (_, _) => l.Appearance.ForeColor = Tema.IkincilMetin;
                editor.Properties.AutoHeight = false;
                editor.Properties.Appearance.Font = Tema.Yazi(11f);
                editor.Properties.Appearance.Options.UseFont = true;
                editor.Height = Tema.S(40);
                editor.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
                editor.Margin = new Padding(0, 0, Tema.S(10), 0);
                editor.AccessibleName = etiket;
                editor.TabIndex = sutun;
                izgara.Controls.Add(l, sutun, 0);
                izgara.Controls.Add(editor, sutun, 1);
                return l;
            }

            Alan(0, "Tutar (₺)", _spnTutar);
            _lblKategori = Alan(1, "Nereye harcadın?", _cmbKategori);
            _lblHesap = Alan(2, "Hangi karttan?", _cmbHesap);
            Alan(3, "Tarih", _dtTarih);
            Alan(4, "Not", _txtNot);
            _spnTutar.Properties.Appearance.Font = Tema.Yazi(13f, FontStyle.Bold);
            _txtNot.Properties.MaxLength = 250;
            _txtNot.Properties.NullValuePrompt = "İsteğe bağlı";

            var btn = new RenkliButon("Kaydet", Tema.Vurgu1, Tema.Vurgu2, SvgIkonlar.BeyazKaydet)
            {
                KartUzerinde = true,
                Size = new Size(Tema.S(124), Tema.S(40)),
                Margin = Padding.Empty,
                TabIndex = 5
            };
            btn.Click += (_, _) => Kaydet();
            izgara.Controls.Add(btn, 5, 1);
            Controls.Add(izgara);

            // Harcama / Gelir seçimi kartın başlık satırında, sağda durur.
            _tur.Location = new Point(Width - _tur.Width - Tema.S(16), Tema.S(12));
            _tur.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _tur.SecimDegisti += (_, _) => TurDegisti();
            Controls.Add(_tur);

            _cmbHesap.EditValueChanged += (_, _) =>
            {
                if (!_dolduruluyor && _cmbHesap.EditValue is int id) HesapSecildi?.Invoke(this, id);
            };
        }

        private string SeciliTur => _tur.SeciliIndeks == 1 ? IslemTuru.Gelir : IslemTuru.Gider;

        /// <summary>Kategori ve kart listelerini yeniler; yazılmakta olan bilgiler korunur.</summary>
        public void Doldur()
        {
            _dolduruluyor = true;
            try
            {
                KategorileriDoldur();
                EditorFabrikasi.HesaplariDoldur(_cmbHesap, _baglam.Finans);
                if (_donem != (_baglam.Ay, _baglam.Yil))
                {
                    _donem = (_baglam.Ay, _baglam.Yil);
                    var bugun = DateTime.Today;
                    _dtTarih.DateTime = _donem == (bugun.Month, bugun.Year) ? bugun : _baglam.DonemBasi;
                }
            }
            finally
            {
                _dolduruluyor = false;
            }
        }

        public void HesapSec(int hesapId) => _cmbHesap.EditValue = hesapId;

        /// <summary>Yanlış kategoriye kayıt olmasın diye, seçim yoksa ilk kategori otomatik seçilmez.</summary>
        private void KategorileriDoldur()
        {
            var onceki = _cmbKategori.EditValue as int?;
            EditorFabrikasi.KategorileriDoldur(_cmbKategori, _baglam.Finans, SeciliTur);
            if (!Equals(_cmbKategori.EditValue, onceki)) _cmbKategori.EditValue = null;
        }

        private void TurDegisti()
        {
            bool gelir = SeciliTur == IslemTuru.Gelir;
            Baslik = gelir ? "Gelir Ekle" : "Harcama Ekle";
            _lblKategori.Text = gelir ? "Nereden geldi?" : "Nereye harcadın?";
            _lblHesap.Text = gelir ? "Hangi hesaba?" : "Hangi karttan?";
            _baglam.Guvenli(KategorileriDoldur);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Açık bir listede Enter seçim yapar; diğer alanlarda kaydeder.
            if (keyData == Keys.Enter && Controls.Count > 0
                && FindForm()?.ActiveControl is var odak && EditorBul(odak) is BaseEdit editor
                && editor is not PopupBaseEdit { IsPopupOpen: true })
            {
                editor.DoValidate();
                Kaydet();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>DevExpress editörlerinde odak, editörün içindeki metin kutusunda olabilir.</summary>
        private static BaseEdit? EditorBul(Control? c)
        {
            while (c is ContainerControl { ActiveControl: { } ic } && c is not BaseEdit) c = ic;
            while (c != null && c is not BaseEdit) c = c.Parent;
            return c as BaseEdit;
        }

        private void Kaydet()
        {
            var hesap = _cmbHesap.GetSelectedDataRow() as HesapOzeti;
            var islem = new Islem
            {
                Tur = SeciliTur,
                KategoriId = _cmbKategori.EditValue as int? ?? 0,
                HesapId = _cmbHesap.EditValue as int? ?? 0,
                OdemeYontemi = hesap?.Tip switch
                {
                    HesapTipi.Nakit => OdemeYontemi.Nakit,
                    HesapTipi.KrediKarti => OdemeYontemi.KrediKarti,
                    _ => OdemeYontemi.BankaKarti
                },
                Tutar = _spnTutar.Value,
                Tarih = _dtTarih.DateTime.Date,
                Aciklama = _txtNot.Text
            };
            string kategori = _cmbKategori.Text;
            if (!_baglam.Guvenli(() => _baglam.Finans.IslemEkle(islem))) return;

            _spnTutar.Value = 0;
            _txtNot.Text = string.Empty;
            _cmbKategori.EditValue = null;
            _baglam.VeriDegistiBildir();
            bool gelir = islem.Tur == IslemTuru.Gelir;
            _baglam.Bildir(gelir ? "Gelir kaydedildi" : "Harcama kaydedildi",
                $"{kategori} • {(gelir ? "+" : "−")}{islem.Tutar:N2} ₺ • {hesap?.TamAd}");
            _spnTutar.Focus();
            _spnTutar.SelectAll();
        }
    }
}
