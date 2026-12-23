using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using KisiselFinansApp.Services;
using KisiselFinansApp.UI.Bilesenler;
using KisiselFinansApp.UI.Sayfalar;

namespace KisiselFinansApp.UI
{
    /// <summary>
    /// Uygulama açılmadan önce gösterilen şifreli giriş penceresi.
    /// İlk açılışta (henüz şifre yokken) şifre oluşturma formuna dönüşür.
    /// </summary>
    public sealed class GirisFormu : XtraForm
    {
        private readonly IKimlikServisi _kimlik;
        private readonly bool _ilkKurulum;
        private readonly TextEdit _txtAd = new();
        private readonly TextEdit _txtSifre = EditorFabrikasi.SifreKutusu();
        private readonly TextEdit _txtTekrar = EditorFabrikasi.SifreKutusu();
        private readonly LabelControl _lblHata = new();

        public GirisFormu(IKimlikServisi kimlik)
        {
            _kimlik = kimlik ?? throw new ArgumentNullException(nameof(kimlik));
            string? ad = kimlik.KullaniciAdiGetir();
            _ilkKurulum = ad == null;

            Text = "Bütçem — Giriş";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Tema.S(860), Tema.S(540));
            IconOptions.SvgImage = SvgIkonlar.MenuKumbara;
            Tema.ZeminUygula(this, kart: true);

            var akis = Tema.ZeminUygula(new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(Tema.S(48), Tema.S(_ilkKurulum ? 44 : 110), Tema.S(48), 0)
            }, kart: true);
            int genislik = ClientSize.Width - Tema.S(380) - Tema.S(96);

            void Yazi(string metin, Font yazi, Color renk, int yukseklik)
            {
                var l = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(genislik, yukseklik), Margin = Padding.Empty };
                l.Appearance.Font = yazi;
                l.Appearance.ForeColor = renk;
                l.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
                l.Appearance.Options.UseFont = l.Appearance.Options.UseForeColor = l.Appearance.Options.UseTextOptions = true;
                akis.Controls.Add(l);
            }

            void Alan(string etiket, TextEdit kutu)
            {
                Yazi(etiket, Tema.KalinYazi(9f), Tema.IkincilMetin, Tema.S(24));
                kutu.Properties.AutoHeight = false;
                kutu.Properties.Appearance.Font = Tema.Yazi(12f);
                kutu.Properties.Appearance.Options.UseFont = true;
                kutu.Size = new Size(genislik, Tema.S(40));
                kutu.Margin = new Padding(0, 0, 0, Tema.S(10));
                kutu.AccessibleName = etiket;
                akis.Controls.Add(kutu);
            }

            Yazi(_ilkKurulum ? "Hoş geldin!" : $"Merhaba, {ad}", Tema.Yazi(20f, FontStyle.Bold), Tema.Metin, Tema.S(42));
            Yazi(_ilkKurulum ? "Uygulamayı korumak için bir giriş şifresi oluştur." : "Devam etmek için şifreni gir.",
                Tema.Yazi(10f), Tema.IkincilMetin, Tema.S(38));
            if (_ilkKurulum)
            {
                _txtAd.Properties.MaxLength = 50;
                Alan("Adın", _txtAd);
            }
            Alan(_ilkKurulum ? $"Şifre (en az {KimlikServisi.EnKisaSifre} karakter)" : "Şifre", _txtSifre);
            if (_ilkKurulum) Alan("Şifre (tekrar)", _txtTekrar);

            var chkGoster = new CheckEdit { Text = "Şifreyi göster", Width = genislik, Margin = Padding.Empty };
            chkGoster.CheckedChanged += (_, _) =>
                _txtSifre.Properties.UseSystemPasswordChar = _txtTekrar.Properties.UseSystemPasswordChar = !chkGoster.Checked;
            akis.Controls.Add(chkGoster);

            _lblHata.AutoSizeMode = LabelAutoSizeMode.None;
            _lblHata.Size = new Size(genislik, Tema.S(34));
            _lblHata.Margin = Padding.Empty;
            _lblHata.Appearance.Font = Tema.KalinYazi(9.5f);
            _lblHata.Appearance.ForeColor = Tema.Gider;
            _lblHata.Appearance.Options.UseFont = _lblHata.Appearance.Options.UseForeColor = true;
            akis.Controls.Add(_lblHata);

            var btn = new RenkliButon(_ilkKurulum ? "Şifreyi oluştur ve başla" : "Giriş yap", Tema.Vurgu1, Tema.Vurgu2)
            {
                KartUzerinde = true,
                Size = new Size(genislik, Tema.S(44)),
                Margin = Padding.Empty
            };
            btn.Click += (_, _) => Onayla();
            akis.Controls.Add(btn);

            Controls.Add(akis);
            Controls.Add(new MarkaPaneli { Dock = DockStyle.Left, Width = Tema.S(380) });
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            (_ilkKurulum ? _txtAd : _txtSifre).Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Düğme odaktayken Enter'ı kendisi işler; aksi halde iki kez onaylanırdı.
            if (keyData == Keys.Enter && ActiveControl is not RenkliButon)
            {
                Onayla();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Onayla()
        {
            _lblHata.Text = string.Empty;
            try
            {
                if (_ilkKurulum)
                {
                    if (_txtSifre.Text != _txtTekrar.Text)
                        throw new InvalidOperationException("Şifreler birbiriyle aynı değil.");
                    if (string.IsNullOrWhiteSpace(_txtAd.Text))
                        throw new InvalidOperationException("Adını yazmalısın.");
                    _kimlik.SifreOlustur(_txtAd.Text, _txtSifre.Text);
                }
                else if (!_kimlik.Dogrula(_txtSifre.Text))
                {
                    _txtSifre.SelectAll();
                    _txtSifre.Focus();
                    throw new InvalidOperationException("Şifre yanlış, tekrar dene.");
                }
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                _lblHata.Text = ex.Message;
            }
        }

        /// <summary>Soldaki gradyan tanıtım alanı.</summary>
        private sealed class MarkaPaneli : CizimKontrolu
        {
            protected override void Ciz(Graphics g)
            {
                using (var f = new LinearGradientBrush(ClientRectangle, Tema.Renk("#4F46E5"), Tema.Renk("#DB2777"), 55f))
                    g.FillRectangle(f, ClientRectangle);
                using (var d = new SolidBrush(Color.FromArgb(24, Color.White)))
                {
                    g.FillEllipse(d, -Tema.S(90), -Tema.S(90), Tema.S(280), Tema.S(280));
                    g.FillEllipse(d, Width - Tema.S(150), Height - Tema.S(190), Tema.S(260), Tema.S(260));
                }

                // Üst üste iki kart çizimi
                KartCiz(g, new RectangleF(Tema.S(92), Tema.S(96), Tema.S(230), Tema.S(136)), 70);
                KartCiz(g, new RectangleF(Tema.S(58), Tema.S(128), Tema.S(230), Tema.S(136)), 120);
                using var simge = Tema.Yazi(26f, FontStyle.Bold);
                MetinYaz(g, "₺", simge, Color.White, new RectangleF(Tema.S(222), Tema.S(206), Tema.S(54), Tema.S(50)), StringAlignment.Center);

                using var b = Tema.Yazi(26f, FontStyle.Bold);
                using var a = Tema.Yazi(11f);
                MetinYaz(g, "Bütçem", b, Color.White, new RectangleF(Tema.S(54), Tema.S(310), Width - Tema.S(80), Tema.S(50)));
                MetinYaz(g, "Kartların, cüzdanın ve harcamaların", a, Color.White, new RectangleF(Tema.S(56), Tema.S(364), Width - Tema.S(70), Tema.S(26)));
                MetinYaz(g, "tek bir yerde.", a, Color.White, new RectangleF(Tema.S(56), Tema.S(390), Width - Tema.S(70), Tema.S(26)));
            }

            private static void KartCiz(Graphics g, RectangleF r, int alfa)
            {
                using (var yol = Tema.YuvarlakDikdortgen(r, Tema.S(16)))
                using (var f = new SolidBrush(Color.FromArgb(alfa, Color.White)))
                    g.FillPath(f, yol);
                using var cip = Tema.YuvarlakDikdortgen(new RectangleF(r.X + Tema.S(20), r.Y + Tema.S(22), Tema.S(38), Tema.S(28)), Tema.S(6));
                using var cf = new SolidBrush(Color.FromArgb(200, Tema.Renk("#FBBF24")));
                g.FillPath(cf, cip);
            }
        }
    }
}
