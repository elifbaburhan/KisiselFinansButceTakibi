using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Animation;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using KisiselFinansApp.Services;
using KisiselFinansApp.Services.YapayZeka;
using KisiselFinansApp.UI;
using KisiselFinansApp.UI.Bilesenler;
using KisiselFinansApp.UI.Sayfalar;

namespace KisiselFinansApp
{
    /// <summary>
    /// Uygulama kabuğu: web panolarındaki gibi sol menü + üst çubuk + sayfa alanı.
    /// Sayfalar <see cref="SayfaTemeli"/>'nden türer; kabuk yalnızca bu soyut tipi tanır.
    /// </summary>
    public partial class Form1 : XtraForm
    {
        private readonly UygulamaBaglami _baglam;
        private readonly KenarMenu _menu = new();
        private readonly UstCubuk _ust = new();
        private readonly NavigationFrame _cerceve = new();
        private readonly AlertControl _bildirim = new();
        private readonly Dictionary<string, (SayfaTemeli Sayfa, NavigationPage Kap)> _sayfalar = new();
        private readonly DonemSecici _donem = new();
        private readonly IkonButon _btnTema = new(SvgIkonlar.GriAy);
        private readonly RenkliButon _btnYeni = new("Harcama Ekle", Tema.Vurgu1, Tema.Vurgu2, SvgIkonlar.BeyazArti) { KartUzerinde = true, Margin = Padding.Empty };
        private SayfaTemeli? _aktif;

        public Form1(IFinansServisi finansServisi, IRaporServisi raporServisi, IButceAnalizServisi analizServisi, IKimlikServisi kimlikServisi)
        {
            InitializeComponent();
            _baglam = new UygulamaBaglami(finansServisi, raporServisi, analizServisi, kimlikServisi, this)
            {
                BildirimGosterici = BildirimGoster,
                IslemPenceresiAcici = IslemPenceresiAc,
                SayfayaGit = anahtar => _menu.Sec(anahtar)
            };

            Text = "Bütçem — Kişisel Finans ve Bütçe Takibi";
            MinimumSize = new Size(Tema.S(1180), Tema.S(740));
            Size = new Size(Tema.S(1440), Tema.S(900));
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            KeyPreview = true;
            IconOptions.SvgImage = SvgIkonlar.MenuKumbara;

            ArayuzuKur();
            SayfalariOlustur();

            _baglam.VeriDegisti += (_, _) => TumunuYenile();
            _baglam.DonemDegisti += (_, _) => TumunuYenile();
        }

        private void ArayuzuKur()
        {
            _bildirim.AutoFormDelay = 2800;
            _bildirim.FormLocation = AlertFormLocation.TopRight;
            _bildirim.ShowPinButton = false;
            _bildirim.AppearanceCaption.Font = Tema.KalinYazi(10f);
            _bildirim.AppearanceCaption.Options.UseFont = true;

            _cerceve.Dock = DockStyle.Fill;
            _cerceve.AllowTransitionAnimation = DefaultBoolean.True;
            _cerceve.TransitionType = Transitions.Fade;

            _donem.Degisti += (_, _) => _baglam.DonemAyarla(_donem.Ay, _donem.Yil);
            _donem.Margin = new Padding(0, 0, Tema.S(10), 0);
            var ipucu = new ToolTip();
            ipucu.SetToolTip(_donem, "Ok tuşlarıyla ay değiştir, ortadaki yazıya çift tıklayınca bu aya dön");
            ipucu.SetToolTip(_btnTema, "Açık / karanlık tema");

            _btnTema.KartUzerinde = true;
            _btnTema.Margin = new Padding(0, 0, Tema.S(10), 0);
            _btnTema.Click += (_, _) => TemaDegistir();

            _btnYeni.Click += (_, _) => IslemPenceresiAc(null);
            ipucu.SetToolTip(_btnYeni, "Taksitli alışveriş dahil ayrıntılı giriş (Ctrl+N)");

            _ust.Sag.Controls.AddRange(new Control[] { _donem, _btnTema, _btnYeni });

            var sagAlan = Tema.ZeminUygula(new Panel { Dock = DockStyle.Fill });
            sagAlan.Controls.Add(_cerceve);
            sagAlan.Controls.Add(_ust);

            Controls.Add(sagAlan);
            Controls.Add(_menu);
        }

        private void SayfalariOlustur()
        {
            var islemler = new IslemlerSayfasi(_baglam);
            var veri = new VeriSayfasi(_baglam);
            veri.ExcelIstendi += (_, _) => islemler.ExcelAktar();

            SayfaEkle(new MenuOgesi("hesaplar", "Ana Sayfa", SvgIkonlar.MenuPano, Tema.Renk("#0EA5E9"), Tema.Renk("#6366F1")) { GrupBasligi = "SIK KULLANILAN" }, new HesaplarSayfasi(_baglam));
            SayfaEkle(new MenuOgesi("islemler", "Harcamalarım", SvgIkonlar.MenuIslemler, Tema.Renk("#EC4899"), Tema.Renk("#F97316")), islemler);
            SayfaEkle(new MenuOgesi("cuzdan", "Cüzdanım", SvgIkonlar.MenuCuzdan, Tema.Renk("#10B981"), Tema.Renk("#0EA5E9")), new CuzdanSayfasi(_baglam));
            SayfaEkle(new MenuOgesi("butce", "Bütçe", SvgIkonlar.MenuButce, Tema.Renk("#10B981"), Tema.Renk("#14B8A6")), new ButceSayfasi(_baglam));
            SayfaEkle(new MenuOgesi("genel", "Aylık Özet", SvgIkonlar.MenuTablo, Tema.Renk("#6366F1"), Tema.Renk("#A855F7")) { GrupBasligi = "DİĞER" }, new GenelBakisSayfasi(_baglam));
            SayfaEkle(new MenuOgesi("kumbara", "Kumbaralar", SvgIkonlar.MenuKumbara, Tema.Renk("#F59E0B"), Tema.Renk("#F472B6")), new KumbaralarSayfasi(_baglam));
            SayfaEkle(new MenuOgesi("sabitler", "Sabit İşlemler", SvgIkonlar.MenuSabit, Tema.Renk("#8B5CF6"), Tema.Renk("#EC4899")), new SabitlerSayfasi(_baglam));
            SayfaEkle(new MenuOgesi("asistan", "Yapay Zeka", SvgIkonlar.MenuAsistan, Tema.Renk("#A855F7"), Tema.Renk("#EC4899")), new AsistanSayfasi(_baglam));
            SayfaEkle(new MenuOgesi("veri", "Veri & Yedek", SvgIkonlar.MenuVeri, Tema.Renk("#06B6D4"), Tema.Renk("#3B82F6")), veri);

            _menu.SecimDegisti += (_, oge) => SayfaGoster(oge.Anahtar);
        }

        private void SayfaEkle(MenuOgesi oge, SayfaTemeli sayfa)
        {
            var kap = new NavigationPage { Caption = oge.Ad };
            kap.Controls.Add(sayfa);
            _cerceve.Pages.Add(kap);
            _sayfalar[oge.Anahtar] = (sayfa, kap);
            _menu.Ekle(oge);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _menu.Sec("hesaplar");
        }

        private void SayfaGoster(string anahtar)
        {
            if (!_sayfalar.TryGetValue(anahtar, out var s)) return;
            _aktif = s.Sayfa;
            _btnYeni.Text = s.Sayfa.HizliGirisVar ? "Taksitli Ekle" : "Harcama Ekle";
            _btnYeni.Invalidate();
            _cerceve.SelectedPage = s.Kap;
            _ust.Ayarla(s.Sayfa.Baslik, s.Sayfa.AltBaslik);
            s.Sayfa.Gosterildi();
        }

        /// <summary>Veri veya dönem değişince: görünür sayfa hemen, diğerleri gösterildiklerinde yenilenir.</summary>
        private void TumunuYenile()
        {
            foreach (var (sayfa, _) in _sayfalar.Values) sayfa.YenilenmeliMi = true;
            if (_aktif == null) return;
            _ust.Ayarla(_aktif.Baslik, _aktif.AltBaslik);
            _aktif.Gosterildi();
        }

        private bool IslemPenceresiAc(int? id)
        {
            using var dlg = new IslemDialogu(_baglam, id);
            if (dlg.ShowDialog(this) != DialogResult.OK) return false;
            _baglam.VeriDegistiBildir();
            return true;
        }

        private void BildirimGoster(string baslik, string mesaj, BildirimTuru tur)
        {
            var ikon = tur switch
            {
                BildirimTuru.Basari => SvgIkonlar.BildirimBasari,
                BildirimTuru.Uyari => SvgIkonlar.BildirimUyari,
                _ => SvgIkonlar.BildirimBilgi
            };
            _bildirim.Show(this, baslik, mesaj, ikon);
        }

        private void TemaDegistir()
        {
            bool karanlik = !Tema.Karanlik;
            UserLookAndFeel.Default.SetSkinStyle(karanlik ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Default);
            Tema.KaranlikAyarla(karanlik);
            _btnTema.Ikon = karanlik ? SvgIkonlar.SariGunes : SvgIkonlar.GriAy;
            _btnTema.Invalidate();
            Refresh();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.N:
                    IslemPenceresiAc(null);
                    return true;
                case Keys.Control | Keys.Left:
                    _donem.Ayarla(_baglam.DonemBasi.AddMonths(-1).Month, _baglam.DonemBasi.AddMonths(-1).Year);
                    return true;
                case Keys.Control | Keys.Right:
                    _donem.Ayarla(_baglam.DonemBasi.AddMonths(1).Month, _baglam.DonemBasi.AddMonths(1).Year);
                    return true;
                case Keys.F5:
                    TumunuYenile();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Üst çubuk: sayfa başlığı, alt başlık ve sağda dönem seçici / tema / yeni işlem.</summary>
        private sealed class UstCubuk : Panel
        {
            private string _baslik = string.Empty;
            private string _alt = string.Empty;

            public UstCubuk()
            {
                Dock = DockStyle.Top;
                Height = Tema.S(78);
                DoubleBuffered = true;
                ResizeRedraw = true;
                Tema.ZeminUygula(this, kart: true);
                Sag = Tema.ZeminUygula(new FlowLayoutPanel
                {
                    Dock = DockStyle.Right,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false,
                    Padding = new Padding(0, Tema.S(20), Tema.S(24), 0)
                }, kart: true);
                Controls.Add(Sag);
                Tema.Degisti += (_, _) => Invalidate();
            }

            public FlowLayoutPanel Sag { get; }

            public void Ayarla(string baslik, string alt)
            {
                _baslik = baslik;
                _alt = alt;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var g = e.Graphics;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                using var b = Tema.Yazi(17f, FontStyle.Bold);
                using var a = Tema.Yazi(9.5f);
                using var bf = new SolidBrush(Tema.Metin);
                using var af = new SolidBrush(Tema.IkincilMetin);
                g.DrawString(_baslik, b, bf, Tema.S(26), Tema.S(10));
                g.DrawString(_alt, a, af, Tema.S(28), Tema.S(46));
                using var kenar = new Pen(Tema.KartKenar);
                g.DrawLine(kenar, 0, Height - 1, Width, Height - 1);
            }
        }
    }
}
