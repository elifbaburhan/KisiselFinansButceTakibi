using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace KisiselFinansApp.UI.Bilesenler
{
    /// <summary>
    /// Özel çizimli tüm bileşenlerin ortak temeli: çift tamponlu çizim, kenar yumuşatma ve
    /// tema değişince otomatik yeniden çizim. Alt sınıflar yalnızca <see cref="Ciz"/>'i uygular.
    /// </summary>
    public abstract class CizimKontrolu : Control
    {
        protected CizimKontrolu()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Tema.Degisti += TemaDegisti;
        }

        /// <summary>Bileşen beyaz bir kartın üzerinde mi (köşe dolgusu kart rengini alır)?</summary>
        public bool KartUzerinde { get; set; }

        /// <summary>Bileşenin arkasındaki yüzeyin rengi (köşeler bu renkle doldurulur).</summary>
        protected virtual Color ZeminRengi => KartUzerinde ? Tema.Kart : Tema.Zemin;

        protected abstract void Ciz(Graphics g);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(ZeminRengi);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Ciz(g);
        }

        private void TemaDegisti(object? sender, EventArgs e)
        {
            if (!IsDisposed) Invalidate();
        }

        protected static void MetinYaz(Graphics g, string metin, Font yazi, Color renk, RectangleF alan,
            StringAlignment yatay = StringAlignment.Near, StringAlignment dikey = StringAlignment.Center)
        {
            using var format = new StringFormat
            {
                Alignment = yatay,
                LineAlignment = dikey,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            using var firca = new SolidBrush(renk);
            g.DrawString(metin, yazi, firca, alan, format);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Tema.Degisti -= TemaDegisti;
            base.Dispose(disposing);
        }
    }

    /// <summary>Kart (beyaz yüzey) içinde duran bileşenler için zemin rengi kart rengidir.</summary>
    public abstract class KartIciCizim : CizimKontrolu
    {
        protected KartIciCizim() => KartUzerinde = true;
    }
}
