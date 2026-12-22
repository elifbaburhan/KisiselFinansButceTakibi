using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.Utils.Svg;

namespace KisiselFinansApp.UI.Bilesenler
{
    /// <summary>SVG ikonu istenen boyutta bit eşleme olarak çizer (önbellekli).</summary>
    public static class IkonCizici
    {
        private static readonly Dictionary<(SvgImage, int), Image> Onbellek = new();

        public static void Ciz(Graphics g, SvgImage? ikon, RectangleF alan)
        {
            if (ikon == null) return;
            int boyut = Math.Max(1, (int)Math.Round(Math.Min(alan.Width, alan.Height)));
            if (!Onbellek.TryGetValue((ikon, boyut), out var resim))
            {
                double olcek = boyut / Math.Max(1.0, ikon.Width);
                resim = SvgBitmap.Create(ikon).Render(null, olcek);
                Onbellek[(ikon, boyut)] = resim;
            }
            g.DrawImage(resim, alan.X + (alan.Width - boyut) / 2f, alan.Y + (alan.Height - boyut) / 2f, boyut, boyut);
        }
    }

    /// <summary>
    /// Web panolarındaki gibi yuvarlak köşeli, başlıklı yüzey. İçine konan kontroller
    /// başlığın altındaki alana yerleşir (Padding ile).
    /// </summary>
    public class Kart : Panel
    {
        private string _baslik;
        private readonly int _baslikYuksekligi;

        public Kart(string baslik = "")
        {
            _baslik = baslik;
            _baslikYuksekligi = string.IsNullOrEmpty(baslik) ? 0 : Tema.S(44);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Padding = new Padding(Tema.S(16), Tema.S(14) + _baslikYuksekligi, Tema.S(16), Tema.S(14));
            Margin = new Padding(Tema.S(8));
            Dock = DockStyle.Fill;
            BackColor = Tema.Kart;
            Tema.Degisti += (_, _) => { BackColor = Tema.Kart; Invalidate(); };
        }

        public string Baslik
        {
            get => _baslik;
            set { _baslik = value; Invalidate(); }
        }

        /// <summary>Başlık satırının sağında gösterilecek kısa bilgi (ör. "Aralık 2026").</summary>
        public string? SagBilgi { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Tema.Zemin);

            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var golge = Tema.YuvarlakDikdortgen(new RectangleF(r.X, r.Y + 2, r.Width, r.Height), Tema.S(14)))
            using (var golgeFirca = new SolidBrush(Color.FromArgb(Tema.Karanlik ? 60 : 14, 30, 34, 80)))
                g.FillPath(golgeFirca, golge);
            using (var yol = Tema.YuvarlakDikdortgen(new RectangleF(r.X, r.Y, r.Width, r.Height - 2), Tema.S(14)))
            using (var firca = new SolidBrush(Tema.Kart))
            using (var kalem = new Pen(Tema.KartKenar))
            {
                g.FillPath(firca, yol);
                g.DrawPath(kalem, yol);
            }

            if (_baslikYuksekligi > 0)
            {
                using var yazi = Tema.KalinYazi(11.5f);
                using var metinFirca = new SolidBrush(Tema.Metin);
                g.DrawString(_baslik, yazi, metinFirca, Tema.S(18), Tema.S(16));
                if (!string.IsNullOrEmpty(SagBilgi))
                {
                    using var kucuk = Tema.Yazi(9f);
                    using var gri = new SolidBrush(Tema.IkincilMetin);
                    var olcu = g.MeasureString(SagBilgi, kucuk);
                    g.DrawString(SagBilgi, kucuk, gri, Width - olcu.Width - Tema.S(18), Tema.S(19));
                }
            }
        }
    }

    /// <summary>Gradyan dolgulu özet kartı (KPI): başlık, büyük değer, alt yazı ve ikon.</summary>
    public sealed class GradyanKart : CizimKontrolu
    {
        private string _deger = "—";
        private string _altYazi = string.Empty;

        public GradyanKart(string baslik, Color renk1, Color renk2, SvgImage? ikon)
        {
            Baslik = baslik;
            Renk1 = renk1;
            Renk2 = renk2;
            Ikon = ikon;
            Dock = DockStyle.Fill;
            Margin = new Padding(Tema.S(8));
        }

        public string Baslik { get; }
        public Color Renk1 { get; }
        public Color Renk2 { get; }
        public SvgImage? Ikon { get; }

        public string Deger { get => _deger; set { _deger = value; Invalidate(); } }
        public string AltYazi { get => _altYazi; set { _altYazi = value; Invalidate(); } }

        protected override void Ciz(Graphics g)
        {
            var r = new RectangleF(0, 0, Width - 1, Height - 3);
            using (var golge = Tema.YuvarlakDikdortgen(new RectangleF(r.X + 2, r.Y + 3, r.Width - 4, r.Height), Tema.S(16)))
            using (var golgeFirca = new SolidBrush(Color.FromArgb(Tema.Karanlik ? 70 : 40, Renk1)))
                g.FillPath(golgeFirca, golge);

            using var yol = Tema.YuvarlakDikdortgen(r, Tema.S(16));
            using (var firca = new LinearGradientBrush(r, Renk1, Renk2, 35f))
                g.FillPath(firca, yol);

            // Dekoratif yarı saydam daireler
            var eski = g.Clip;
            g.SetClip(yol);
            using (var daire = new SolidBrush(Color.FromArgb(28, Color.White)))
            {
                g.FillEllipse(daire, r.Right - r.Height * 0.9f, -r.Height * 0.35f, r.Height * 1.1f, r.Height * 1.1f);
                g.FillEllipse(daire, r.Right - r.Height * 0.45f, r.Height * 0.45f, r.Height * 0.8f, r.Height * 0.8f);
            }
            g.Clip = eski;

            float ic = Tema.S(18);
            float ikonBoyut = Tema.S(40);
            var ikonAlani = new RectangleF(r.Right - ic - ikonBoyut, ic, ikonBoyut, ikonBoyut);
            using (var ikonZemin = new SolidBrush(Color.FromArgb(45, Color.White)))
                g.FillEllipse(ikonZemin, ikonAlani);
            IkonCizici.Ciz(g, Ikon, RectangleF.Inflate(ikonAlani, -Tema.S(9), -Tema.S(9)));

            using var baslikYazi = Tema.Yazi(9.5f);
            using var degerYazi = Tema.Yazi(19f, FontStyle.Bold);
            using var altYazi = Tema.Yazi(8.5f);
            float metinGenislik = r.Width - ic * 2 - ikonBoyut;
            MetinYaz(g, Baslik, baslikYazi, Color.FromArgb(230, Color.White), new RectangleF(ic, ic, metinGenislik, Tema.S(22)));
            MetinYaz(g, Deger, degerYazi, Color.White, new RectangleF(ic, ic + Tema.S(22), r.Width - ic * 2, Tema.S(40)));
            if (!string.IsNullOrEmpty(AltYazi))
                MetinYaz(g, AltYazi, altYazi, Color.FromArgb(215, Color.White), new RectangleF(ic, r.Bottom - ic - Tema.S(18), r.Width - ic * 2, Tema.S(20)));
        }
    }

    /// <summary>Gradyan dolgulu, yuvarlak köşeli vurgu düğmesi.</summary>
    public sealed class RenkliButon : CizimKontrolu
    {
        private bool _uzerinde;
        private bool _basili;

        public RenkliButon(string metin, Color renk1, Color renk2, SvgImage? ikon = null)
        {
            Text = metin;
            Renk1 = renk1;
            Renk2 = renk2;
            Ikon = ikon;
            Cursor = Cursors.Hand;
            Height = Tema.S(38);
            using var yazi = Tema.KalinYazi(10f);
            Width = TextRenderer.MeasureText(metin, yazi).Width + Tema.S(ikon == null ? 36 : 58);
            TabStop = true;
        }

        public Color Renk1 { get; set; }
        public Color Renk2 { get; set; }
        public SvgImage? Ikon { get; set; }

        protected override void Ciz(Graphics g)
        {
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using var yol = Tema.YuvarlakDikdortgen(r, Tema.S(10));
            Color a = Enabled ? Renk1 : Color.Gray, b = Enabled ? Renk2 : Color.DarkGray;
            if (_uzerinde && Enabled) { a = Tema.Karistir(a, Color.White, 0.12f); b = Tema.Karistir(b, Color.White, 0.12f); }
            if (_basili) { a = Tema.Karistir(a, Color.Black, 0.12f); b = Tema.Karistir(b, Color.Black, 0.12f); }
            using (var firca = new LinearGradientBrush(r, a, b, 0f))
                g.FillPath(firca, yol);
            if (Focused)
                using (var kalem = new Pen(Color.FromArgb(160, Color.White), 1.5f) { DashStyle = DashStyle.Dot })
                    g.DrawPath(kalem, Tema.YuvarlakDikdortgen(RectangleF.Inflate(r, -3, -3), Tema.S(8)));

            using var yazi = Tema.KalinYazi(10f);
            var olcu = g.MeasureString(Text, yazi);
            float ikonBoyut = Ikon == null ? 0 : Tema.S(18);
            float bosluk = Ikon == null ? 0 : Tema.S(8);
            float x = (Width - olcu.Width - ikonBoyut - bosluk) / 2f;
            if (Ikon != null)
                IkonCizici.Ciz(g, Ikon, new RectangleF(x, (Height - ikonBoyut) / 2f, ikonBoyut, ikonBoyut));
            MetinYaz(g, Text, yazi, Color.White, new RectangleF(x + ikonBoyut + bosluk, 0, olcu.Width + 2, Height));
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; _basili = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _basili = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _basili = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
            base.OnKeyDown(e);
        }
    }

    /// <summary>Banka kartı görünümlü hesap kartı.</summary>
    public sealed class HesapKarti : CizimKontrolu
    {
        private bool _secili;
        private bool _uzerinde;

        public HesapKarti(int hesapId, string ad, decimal bakiye, decimal acilis, Color renk1, Color renk2)
        {
            HesapId = hesapId;
            Ad = ad;
            Bakiye = bakiye;
            Acilis = acilis;
            Renk1 = renk1;
            Renk2 = renk2;
            Size = new Size(Tema.S(240), Tema.S(150));
            Margin = new Padding(Tema.S(8));
            Cursor = Cursors.Hand;
        }

        public int HesapId { get; }
        public string Ad { get; }
        public decimal Bakiye { get; }
        public decimal Acilis { get; }
        public Color Renk1 { get; }
        public Color Renk2 { get; }

        public bool Secili { get => _secili; set { _secili = value; Invalidate(); } }

        protected override void Ciz(Graphics g)
        {
            var r = new RectangleF(Tema.S(3), Tema.S(3), Width - Tema.S(7), Height - Tema.S(8));
            if (_uzerinde && !_secili) r.Offset(0, -1);
            using (var golge = Tema.YuvarlakDikdortgen(new RectangleF(r.X + 2, r.Y + 4, r.Width - 4, r.Height), Tema.S(16)))
            using (var gf = new SolidBrush(Color.FromArgb(_secili ? 90 : 40, Renk1)))
                g.FillPath(gf, golge);
            using var yol = Tema.YuvarlakDikdortgen(r, Tema.S(16));
            using (var firca = new LinearGradientBrush(r, Renk1, Renk2, 45f))
                g.FillPath(firca, yol);

            var eski = g.Clip;
            g.SetClip(yol);
            using (var daire = new SolidBrush(Color.FromArgb(30, Color.White)))
            {
                g.FillEllipse(daire, r.Right - Tema.S(110), r.Y - Tema.S(60), Tema.S(170), Tema.S(170));
                g.FillEllipse(daire, r.Right - Tema.S(60), r.Bottom - Tema.S(60), Tema.S(120), Tema.S(120));
            }
            g.Clip = eski;

            if (_secili)
                using (var kalem = new Pen(Color.White, Tema.S(2.5f)))
                    g.DrawPath(kalem, Tema.YuvarlakDikdortgen(RectangleF.Inflate(r, -Tema.S(2), -Tema.S(2)), Tema.S(14)));

            float ic = Tema.S(18);
            using var adYazi = Tema.KalinYazi(10.5f);
            using var kucuk = Tema.Yazi(8.5f);
            using var bakiyeYazi = Tema.Yazi(18f, FontStyle.Bold);
            MetinYaz(g, Ad, adYazi, Color.White, new RectangleF(r.X + ic, r.Y + ic - 2, r.Width - ic * 2, Tema.S(24)));
            // Çip
            using (var cip = new SolidBrush(Color.FromArgb(90, Color.White)))
                g.FillPath(cip, Tema.YuvarlakDikdortgen(new RectangleF(r.Right - ic - Tema.S(34), r.Y + ic, Tema.S(34), Tema.S(24)), Tema.S(5)));
            MetinYaz(g, "Güncel bakiye", kucuk, Color.FromArgb(220, Color.White), new RectangleF(r.X + ic, r.Y + Tema.S(58), r.Width, Tema.S(18)));
            MetinYaz(g, $"{Bakiye:N2} ₺", bakiyeYazi, Color.White, new RectangleF(r.X + ic, r.Y + Tema.S(74), r.Width - ic * 2, Tema.S(34)));
            MetinYaz(g, $"Açılış: {Acilis:N2} ₺", kucuk, Color.FromArgb(200, Color.White), new RectangleF(r.X + ic, r.Bottom - ic - Tema.S(12), r.Width - ic * 2, Tema.S(18)));
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }
    }

    /// <summary>Tıklanabilir büyük işlem kutusu (Veri &amp; Yedek sayfası).</summary>
    public sealed class IslemKutusu : CizimKontrolu
    {
        private bool _uzerinde;

        public IslemKutusu(string baslik, string aciklama, Color renk1, Color renk2, SvgImage? ikon)
        {
            Baslik = baslik;
            Aciklama = aciklama;
            Renk1 = renk1;
            Renk2 = renk2;
            Ikon = ikon;
            Size = new Size(Tema.S(250), Tema.S(170));
            Margin = new Padding(Tema.S(10));
            Cursor = Cursors.Hand;
        }

        public string Baslik { get; }
        public string Aciklama { get; }
        public Color Renk1 { get; }
        public Color Renk2 { get; }
        public SvgImage? Ikon { get; }

        protected override void Ciz(Graphics g)
        {
            var r = new RectangleF(Tema.S(2), _uzerinde ? Tema.S(1) : Tema.S(3), Width - Tema.S(5), Height - Tema.S(7));
            using (var golge = Tema.YuvarlakDikdortgen(new RectangleF(r.X, r.Y + 3, r.Width, r.Height), Tema.S(16)))
            using (var gf = new SolidBrush(_uzerinde ? Color.FromArgb(55, Renk1) : Color.FromArgb(Tema.Karanlik ? 60 : 16, 30, 34, 80)))
                g.FillPath(gf, golge);
            using var yol = Tema.YuvarlakDikdortgen(r, Tema.S(16));
            using (var firca = new SolidBrush(Tema.Kart))
                g.FillPath(firca, yol);
            using (var kalem = new Pen(_uzerinde ? Renk1 : Tema.KartKenar, _uzerinde ? 1.5f : 1f))
                g.DrawPath(kalem, yol);

            float ic = Tema.S(20);
            var ikonAlani = new RectangleF(r.X + ic, r.Y + ic, Tema.S(48), Tema.S(48));
            using (var ikonYol = Tema.YuvarlakDikdortgen(ikonAlani, Tema.S(12)))
            using (var ikonFirca = new LinearGradientBrush(ikonAlani, Renk1, Renk2, 45f))
                g.FillPath(ikonFirca, ikonYol);
            IkonCizici.Ciz(g, Ikon, RectangleF.Inflate(ikonAlani, -Tema.S(12), -Tema.S(12)));

            using var baslikYazi = Tema.KalinYazi(11.5f);
            using var aciklamaYazi = Tema.Yazi(9f);
            MetinYaz(g, Baslik, baslikYazi, Tema.Metin, new RectangleF(r.X + ic, r.Y + Tema.S(80), r.Width - ic * 2, Tema.S(26)));
            using var gri = new SolidBrush(Tema.IkincilMetin);
            g.DrawString(Aciklama, aciklamaYazi, gri, new RectangleF(r.X + ic, r.Y + Tema.S(108), r.Width - ic * 2, r.Height - Tema.S(112)));
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }
    }
}
