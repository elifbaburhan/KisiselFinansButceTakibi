using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Utils.Svg;

namespace KisiselFinansApp.UI.Bilesenler
{
    public sealed record MenuOgesi(string Anahtar, string Ad, SvgImage Ikon, Color Renk1, Color Renk2)
    {
        /// <summary>Doluysa öğenin üstünde yeni bir menü grubu başlığı gösterilir.</summary>
        public string? GrupBasligi { get; init; }
    }

    /// <summary>Gradyan zeminli, ikonlu sol kenar menüsü (web panolarındaki "sidebar").</summary>
    public sealed class KenarMenu : CizimKontrolu
    {
        private readonly List<MenuOgesi> _ogeler = new();
        private int _secili;
        private int _uzerinde = -1;

        public event EventHandler<MenuOgesi>? SecimDegisti;

        public KenarMenu()
        {
            Dock = DockStyle.Left;
            Width = Tema.S(236);
            Cursor = Cursors.Hand;
        }

        private float UstBosluk => Tema.S(104);
        private float SatirYuksekligi => Tema.S(46);
        private float GrupBoslugu => Tema.S(32);

        public void Ekle(MenuOgesi oge) { _ogeler.Add(oge); Invalidate(); }

        public MenuOgesi? Secili => _secili >= 0 && _secili < _ogeler.Count ? _ogeler[_secili] : null;

        public void Sec(string anahtar)
        {
            int i = _ogeler.FindIndex(o => o.Anahtar == anahtar);
            if (i < 0) return;
            _secili = i;
            Invalidate();
            SecimDegisti?.Invoke(this, _ogeler[i]);
        }

        private RectangleF SatirAlani(int i) =>
            new(Tema.S(14), UstBosluk + i * (SatirYuksekligi + Tema.S(4))
                + _ogeler.Take(i + 1).Skip(1).Count(o => o.GrupBasligi != null) * GrupBoslugu, Width - Tema.S(28), SatirYuksekligi);

        private int SatirBul(Point p)
        {
            for (int i = 0; i < _ogeler.Count; i++)
                if (SatirAlani(i).Contains(p)) return i;
            return -1;
        }

        protected override void Ciz(Graphics g)
        {
            using (var zemin = new LinearGradientBrush(ClientRectangle, Tema.MenuUst, Tema.MenuAlt, 90f))
                g.FillRectangle(zemin, ClientRectangle);

            // Dekor
            using (var dekor = new SolidBrush(Color.FromArgb(18, Color.White)))
            {
                g.FillEllipse(dekor, -Tema.S(80), Height - Tema.S(220), Tema.S(260), Tema.S(260));
                g.FillEllipse(dekor, Width - Tema.S(90), Height - Tema.S(120), Tema.S(160), Tema.S(160));
            }

            // Logo
            var logo = new RectangleF(Tema.S(22), Tema.S(28), Tema.S(44), Tema.S(44));
            using (var logoYol = Tema.YuvarlakDikdortgen(logo, Tema.S(12)))
            using (var logoFirca = new LinearGradientBrush(logo, Tema.Renk("#F472B6"), Tema.Renk("#FBBF24"), 45f))
                g.FillPath(logoFirca, logoYol);
            using (var logoYazi = Tema.Yazi(18f, FontStyle.Bold))
                MetinYaz(g, "₺", logoYazi, Color.White, logo, StringAlignment.Center);
            using (var marka = Tema.Yazi(15f, FontStyle.Bold))
                MetinYaz(g, "Bütçem", marka, Color.White, new RectangleF(logo.Right + Tema.S(12), logo.Y - Tema.S(2), Tema.S(150), Tema.S(26)));
            using (var alt = Tema.Yazi(8.5f))
                MetinYaz(g, "Kişisel finans paneli", alt, Tema.MenuMetin, new RectangleF(logo.Right + Tema.S(12), logo.Y + Tema.S(22), Tema.S(150), Tema.S(20)));

            using var etiket = Tema.Yazi(8f, FontStyle.Bold);

            using var yazi = Tema.Yazi(10.5f);
            using var seciliYazi = Tema.KalinYazi(10.5f);
            for (int i = 0; i < _ogeler.Count; i++)
            {
                var oge = _ogeler[i];
                var r = SatirAlani(i);
                bool secili = i == _secili;
                if (oge.GrupBasligi != null)
                    MetinYaz(g, oge.GrupBasligi, etiket, Color.FromArgb(190, Tema.MenuMetin), new RectangleF(Tema.S(26), r.Y - Tema.S(25), Tema.S(180), Tema.S(20)));
                if (secili || i == _uzerinde)
                {
                    using var yol = Tema.YuvarlakDikdortgen(r, Tema.S(12));
                    using var f = new SolidBrush(Color.FromArgb(secili ? 40 : 18, Color.White));
                    g.FillPath(f, yol);
                }
                if (secili)
                {
                    var serit = new RectangleF(r.X - Tema.S(14), r.Y + Tema.S(10), Tema.S(5), r.Height - Tema.S(20));
                    using var sf = new LinearGradientBrush(serit, oge.Renk1, oge.Renk2, 90f);
                    g.FillPath(sf, Tema.YuvarlakDikdortgen(serit, Tema.S(2)));
                }

                var ikonKutu = new RectangleF(r.X + Tema.S(8), r.Y + Tema.S(7), Tema.S(32), Tema.S(32));
                using (var ikonYol = Tema.YuvarlakDikdortgen(ikonKutu, Tema.S(9)))
                {
                    if (secili)
                    {
                        using var ik = new LinearGradientBrush(ikonKutu, oge.Renk1, oge.Renk2, 45f);
                        g.FillPath(ik, ikonYol);
                    }
                    else
                    {
                        using var ik = new SolidBrush(Color.FromArgb(28, Color.White));
                        g.FillPath(ik, ikonYol);
                    }
                }
                IkonCizici.Ciz(g, oge.Ikon, RectangleF.Inflate(ikonKutu, -Tema.S(8), -Tema.S(8)));
                MetinYaz(g, oge.Ad, secili ? seciliYazi : yazi, secili ? Color.White : Tema.MenuMetin,
                    new RectangleF(ikonKutu.Right + Tema.S(12), r.Y, r.Right - ikonKutu.Right - Tema.S(12), r.Height));
            }

            // Alt bilgi kartı
            var bilgi = new RectangleF(Tema.S(16), Height - Tema.S(92), Width - Tema.S(32), Tema.S(72));
            if (_ogeler.Count > 0 && bilgi.Y > SatirAlani(_ogeler.Count - 1).Bottom + Tema.S(10))
            {
                using var bilgiYol = Tema.YuvarlakDikdortgen(bilgi, Tema.S(14));
                using var bilgiFirca = new LinearGradientBrush(bilgi, Color.FromArgb(70, Tema.Vurgu2), Color.FromArgb(70, Tema.Vurgu1), 0f);
                g.FillPath(bilgiFirca, bilgiYol);
                using var b1 = Tema.KalinYazi(9.5f);
                using var b2 = Tema.Yazi(8.5f);
                MetinYaz(g, "✦ Yapay zeka asistanı", b1, Color.White, new RectangleF(bilgi.X + Tema.S(14), bilgi.Y + Tema.S(12), bilgi.Width - Tema.S(20), Tema.S(22)));
                MetinYaz(g, "Harcamalarını sor, öneri al", b2, Tema.MenuMetin, new RectangleF(bilgi.X + Tema.S(14), bilgi.Y + Tema.S(36), bilgi.Width - Tema.S(20), Tema.S(20)));
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = SatirBul(e.Location);
            if (i != _uzerinde) { _uzerinde = i; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _uzerinde = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = SatirBul(e.Location);
            if (i >= 0 && i != _secili) Sec(_ogeler[i].Anahtar);
            else if (i < 0 && e.Y > Height - Tema.S(92)) Sec("asistan");
            base.OnMouseClick(e);
        }
    }

    /// <summary>"‹ Aralık 2026 ›" biçiminde dönem (ay/yıl) seçici. Ortadaki yazıya çift tıklamak bu aya döner.</summary>
    public sealed class DonemSecici : CizimKontrolu
    {
        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
        private DateTime _donem = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        private int _uzerinde; // -1 sol, 1 sağ, 0 yok

        public event EventHandler? Degisti;

        public DonemSecici()
        {
            Size = new Size(Tema.S(200), Tema.S(38));
            Cursor = Cursors.Hand;
            KartUzerinde = true;
        }

        public int Ay => _donem.Month;
        public int Yil => _donem.Year;
        public string Ad => Tr.TextInfo.ToTitleCase(_donem.ToString("MMMM yyyy", Tr));

        public void Ayarla(int ay, int yil)
        {
            _donem = new DateTime(yil, ay, 1);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        private RectangleF Sol => new(Tema.S(3), Tema.S(3), Height - Tema.S(6), Height - Tema.S(6));
        private RectangleF Sag => new(Width - Height + Tema.S(3), Tema.S(3), Height - Tema.S(6), Height - Tema.S(6));

        protected override void Ciz(Graphics g)
        {
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var yol = Tema.YuvarlakDikdortgen(r, Height / 2f))
            using (var f = new SolidBrush(Tema.IzKaydi))
                g.FillPath(f, yol);

            foreach (var (alan, yon, metin) in new[] { (Sol, -1, "‹"), (Sag, 1, "›") })
            {
                using (var f = new SolidBrush(_uzerinde == yon ? Tema.Vurgu1 : Tema.Kart))
                    g.FillEllipse(f, alan);
                using var ok = Tema.Yazi(13f, FontStyle.Bold);
                MetinYaz(g, metin, ok, _uzerinde == yon ? Color.White : Tema.Metin, new RectangleF(alan.X, alan.Y - Tema.S(2), alan.Width, alan.Height), StringAlignment.Center);
            }

            using var yazi = Tema.KalinYazi(10f);
            MetinYaz(g, Ad, yazi, Tema.Metin, new RectangleF(Sol.Right, 0, Sag.Left - Sol.Right, Height), StringAlignment.Center);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int u = Sol.Contains(e.Location) ? -1 : Sag.Contains(e.Location) ? 1 : 0;
            if (u != _uzerinde) { _uzerinde = u; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _uzerinde = 0; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (Sol.Contains(e.Location)) Ayarla(_donem.AddMonths(-1).Month, _donem.AddMonths(-1).Year);
            else if (Sag.Contains(e.Location)) Ayarla(_donem.AddMonths(1).Month, _donem.AddMonths(1).Year);
            base.OnMouseClick(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (!Sol.Contains(e.Location) && !Sag.Contains(e.Location))
                Ayarla(DateTime.Today.Month, DateTime.Today.Year);
            base.OnMouseDoubleClick(e);
        }
    }

    /// <summary>Hap biçimli seçenek grubu (ör. Tümü / Gelir / Gider).</summary>
    public sealed class SekmeSecici : CizimKontrolu
    {
        private readonly string[] _secenekler;
        private readonly Color[] _renkler;
        private int _secili;

        public event EventHandler? SecimDegisti;

        public SekmeSecici(string[] secenekler, Color[] renkler)
        {
            _secenekler = secenekler;
            _renkler = renkler;
            Height = Tema.S(38);
            Width = Tema.S(96) * secenekler.Length + Tema.S(8);
            Cursor = Cursors.Hand;
        }

        public int SeciliIndeks
        {
            get => _secili;
            set
            {
                if (value == _secili || value < 0 || value >= _secenekler.Length) return;
                _secili = value;
                Invalidate();
                SecimDegisti?.Invoke(this, EventArgs.Empty);
            }
        }

        public string SeciliMetin => _secenekler[_secili];

        private RectangleF Dilim(int i)
        {
            float w = (Width - Tema.S(8)) / (float)_secenekler.Length;
            return new RectangleF(Tema.S(4) + i * w, Tema.S(4), w, Height - Tema.S(8));
        }

        protected override void Ciz(Graphics g)
        {
            using (var yol = Tema.YuvarlakDikdortgen(new RectangleF(0, 0, Width - 1, Height - 1), Tema.S(10)))
            using (var f = new SolidBrush(Tema.IzKaydi))
                g.FillPath(f, yol);

            using var yazi = Tema.KalinYazi(9.5f);
            for (int i = 0; i < _secenekler.Length; i++)
            {
                var r = Dilim(i);
                if (i == _secili)
                {
                    Color c = _renkler[i % _renkler.Length];
                    using var yol = Tema.YuvarlakDikdortgen(r, Tema.S(8));
                    using var f = new LinearGradientBrush(r, c, Tema.Karistir(c, Color.White, 0.2f), 0f);
                    g.FillPath(f, yol);
                }
                MetinYaz(g, _secenekler[i], yazi, i == _secili ? Color.White : Tema.IkincilMetin, r, StringAlignment.Center);
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            for (int i = 0; i < _secenekler.Length; i++)
                if (Dilim(i).Contains(e.Location)) SeciliIndeks = i;
            base.OnMouseClick(e);
        }
    }

    /// <summary>Yuvarlak, yalnızca ikonlu düğme (tema değiştirici vb.).</summary>
    public sealed class IkonButon : CizimKontrolu
    {
        private bool _uzerinde;

        public IkonButon(SvgImage ikon)
        {
            Ikon = ikon;
            Size = new Size(Tema.S(38), Tema.S(38));
            Cursor = Cursors.Hand;
        }

        public SvgImage Ikon { get; set; }

        protected override void Ciz(Graphics g)
        {
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var f = new SolidBrush(_uzerinde ? Tema.Karistir(Tema.IzKaydi, Tema.Vurgu1, 0.15f) : Tema.IzKaydi))
                g.FillEllipse(f, r);
            IkonCizici.Ciz(g, Ikon, RectangleF.Inflate(r, -Tema.S(10), -Tema.S(10)));
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }
    }

    /// <summary>Genel bakış sayfasının üstündeki renkli karşılama bandı.</summary>
    public sealed class KarsilamaBandi : CizimKontrolu
    {
        private string _baslik = string.Empty;
        private string _aciklama = string.Empty;
        private bool _butonUzerinde;

        public event EventHandler? AksiyonTiklandi;

        public KarsilamaBandi()
        {
            Dock = DockStyle.Fill;
            Margin = new Padding(Tema.S(8));
        }

        public string AksiyonMetni { get; set; } = "✦  Yapay zekaya analiz ettir";

        public void Ayarla(string baslik, string aciklama)
        {
            _baslik = baslik;
            _aciklama = aciklama;
            Invalidate();
        }

        private RectangleF ButonAlani
        {
            get
            {
                float w = Tema.S(230), h = Tema.S(42);
                return new RectangleF(Width - w - Tema.S(30), (Height - h) / 2f, w, h);
            }
        }

        protected override void Ciz(Graphics g)
        {
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using var yol = Tema.YuvarlakDikdortgen(r, Tema.S(18));
            using (var f = new LinearGradientBrush(r, Tema.Renk("#6366F1"), Tema.Renk("#EC4899"), 0f))
            {
                var karisim = new ColorBlend
                {
                    Colors = new[] { Tema.Renk("#4F46E5"), Tema.Renk("#9333EA"), Tema.Renk("#EC4899") },
                    Positions = new[] { 0f, 0.55f, 1f }
                };
                f.InterpolationColors = karisim;
                g.FillPath(f, yol);
            }

            var eski = g.Clip;
            g.SetClip(yol);
            using (var d = new SolidBrush(Color.FromArgb(26, Color.White)))
            {
                g.FillEllipse(d, Width * 0.55f, -Height * 0.9f, Height * 2.2f, Height * 2.2f);
                g.FillEllipse(d, Width * 0.38f, Height * 0.45f, Height * 1.1f, Height * 1.1f);
                g.FillEllipse(d, -Height * 0.5f, -Height * 0.6f, Height * 1.3f, Height * 1.3f);
            }
            g.Clip = eski;

            using var b = Tema.Yazi(17f, FontStyle.Bold);
            using var a = Tema.Yazi(10f);
            float ic = Tema.S(30);
            float metinG = ButonAlani.Left - ic - Tema.S(20);
            MetinYaz(g, _baslik, b, Color.White, new RectangleF(ic, Height / 2f - Tema.S(36), metinG, Tema.S(38)));
            MetinYaz(g, _aciklama, a, Color.FromArgb(230, Color.White), new RectangleF(ic, Height / 2f + Tema.S(4), metinG, Tema.S(26)));

            var btn = ButonAlani;
            using (var by = Tema.YuvarlakDikdortgen(btn, btn.Height / 2f))
            using (var bf = new SolidBrush(_butonUzerinde ? Color.White : Color.FromArgb(235, Color.White)))
                g.FillPath(bf, by);
            using var bt = Tema.KalinYazi(10f);
            MetinYaz(g, AksiyonMetni, bt, Tema.Renk("#7C3AED"), btn, StringAlignment.Center);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool u = ButonAlani.Contains(e.Location);
            Cursor = u ? Cursors.Hand : Cursors.Default;
            if (u != _butonUzerinde) { _butonUzerinde = u; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (ButonAlani.Contains(e.Location)) AksiyonTiklandi?.Invoke(this, EventArgs.Empty);
            base.OnMouseClick(e);
        }
    }
}
