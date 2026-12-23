using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using KisiselFinansApp.Models.Raporlar;

namespace KisiselFinansApp.UI.Bilesenler
{
    /// <summary>Üzerine gelinen bölgenin değerini ipucu olarak gösteren grafiklerin temeli.</summary>
    public abstract class IpucluGrafik : KartIciCizim
    {
        private readonly ToolTip _ipucu = new() { InitialDelay = 150, ReshowDelay = 50 };
        private string? _gosterilen;

        /// <summary>Verilen noktadaki ipucu metni; yoksa null.</summary>
        protected abstract string? IpucuBul(Point nokta);

        protected override void OnMouseMove(MouseEventArgs e)
        {
            string? metin = IpucuBul(e.Location);
            if (metin != _gosterilen)
            {
                _gosterilen = metin;
                _ipucu.SetToolTip(this, metin);
            }
            base.OnMouseMove(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _ipucu.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Her kart için bir satır: çubuğun renkli dilimleri nereye harcandığını, açık renkli son dilim ne kaldığını gösterir.
    /// </summary>
    public sealed class KartHarcamaGrafigi : IpucluGrafik
    {
        private readonly List<(RectangleF Alan, string Metin)> _bolgeler = new();
        private IReadOnlyList<KartDurumu> _kartlar = Array.Empty<KartDurumu>();

        public KartHarcamaGrafigi() => Dock = DockStyle.Top;

        public IReadOnlyList<KartDurumu> Kartlar
        {
            get => _kartlar;
            set
            {
                _kartlar = value ?? Array.Empty<KartDurumu>();
                Height = Math.Max(1, _kartlar.Count) * SatirYuksekligi;
                Invalidate();
            }
        }

        private static int SatirYuksekligi => Tema.S(64);
        private static Color KalanRengi => Tema.Karanlik ? Tema.Renk("#4A4A58") : Tema.Renk("#D5DAE8");

        protected override void Ciz(Graphics g)
        {
            _bolgeler.Clear();
            using var ad = Tema.KalinYazi(10f);
            using var kucuk = Tema.Yazi(9f);
            for (int i = 0; i < _kartlar.Count; i++)
            {
                var k = _kartlar[i];
                float y = i * SatirYuksekligi;
                float ic = Tema.S(10), w = Width - ic * 2 - Tema.S(2);
                string sag = k.LimitEksik
                    ? $"Harcanan {k.Gider:N0} ₺  •  Limit girilmemiş"
                    : $"Harcanan {k.Gider:N0} ₺  •  Kalan {k.Kalan:N0} ₺";
                MetinYaz(g, k.Hesap.TamAd, ad, Tema.Metin, new RectangleF(ic, y + Tema.S(5), w * 0.5f, Tema.S(24)));
                MetinYaz(g, sag, kucuk, Tema.IkincilMetin, new RectangleF(ic + w * 0.4f, y + Tema.S(5), w * 0.6f, Tema.S(24)), StringAlignment.Far);

                var dilimler = k.Harcamalar.Select(h => (Ad: h.Kategori, h.Tutar, Renk: Tema.AdaGoreRenk(h.Kategori))).ToList();
                if (!k.LimitEksik && k.Kalan > 0) dilimler.Add(("Kalan", k.Kalan, KalanRengi));
                decimal toplam = dilimler.Sum(d => d.Tutar);
                var cubuk = new RectangleF(ic, y + Tema.S(34), w, Tema.S(16));
                if (toplam <= 0)
                {
                    MetinYaz(g, "Bu dönemde harcama yok, bakiye boş", kucuk, Tema.IkincilMetin, cubuk);
                    continue;
                }

                float x = cubuk.X, bosluk = Tema.S(2f);
                foreach (var d in dilimler)
                {
                    float gen = (float)(d.Tutar / toplam) * cubuk.Width;
                    var r = new RectangleF(x, cubuk.Y, Math.Max(1.5f, gen - bosluk), cubuk.Height);
                    using (var f = new SolidBrush(d.Renk))
                    using (var yol = Tema.YuvarlakDikdortgen(r, Tema.S(4)))
                        g.FillPath(f, yol);
                    _bolgeler.Add((new RectangleF(x, y + Tema.S(26), Math.Max(gen, 3), Tema.S(32)),
                        $"{d.Tutar:N2} ₺\n{k.Hesap.TamAd} — {d.Ad} (%{d.Tutar / toplam * 100m:0.#})"));
                    x += gen;
                }
            }
        }

        protected override string? IpucuBul(Point p) =>
            _bolgeler.Where(b => b.Alan.Contains(p)).Select(b => b.Metin).FirstOrDefault();
    }

    /// <summary>Kalan paranın gün gün değişimi (tek seri alan grafiği, imleci izleyen kılavuz çizgili).</summary>
    public sealed class SeyirGrafigi : IpucluGrafik
    {
        private IReadOnlyList<GunlukKalan> _veri = Array.Empty<GunlukKalan>();
        private int _uzerinde = -1;

        public SeyirGrafigi() => Dock = DockStyle.Fill;

        public IReadOnlyList<GunlukKalan> Veri
        {
            get => _veri;
            set { _veri = value ?? Array.Empty<GunlukKalan>(); _uzerinde = -1; Invalidate(); }
        }

        private RectangleF Alan => new(Tema.S(62), Tema.S(24), Width - Tema.S(62) - Tema.S(20), Height - Tema.S(52));
        private float X(int i) => _veri.Count == 1 ? Alan.Left : Alan.Left + Alan.Width * i / (_veri.Count - 1);

        protected override void Ciz(Graphics g)
        {
            using var kucuk = Tema.Yazi(8.5f);
            var alan = Alan;
            if (_veri.Count == 0 || alan.Height < 20 || alan.Width < 20)
            {
                MetinYaz(g, "Bu dönem için gösterilecek hareket yok", kucuk, Tema.IkincilMetin, ClientRectangle, StringAlignment.Center);
                return;
            }

            // Alan dolgusu sıfırdan başladığı için eksen her zaman sıfırı içerir.
            decimal enAz = Math.Min(0m, _veri.Min(v => v.Kalan)), enCok = Math.Max(1m, _veri.Max(v => v.Kalan));
            decimal adim = CubukGrafik.GuzelAdim((enCok - enAz) / 4m);
            enAz = Math.Floor(enAz / adim) * adim;
            enCok = Math.Ceiling(enCok / adim) * adim;
            float Y(decimal d) => alan.Bottom - (float)((d - enAz) / (enCok - enAz)) * alan.Height;

            using (var izgara = new Pen(Tema.IzKaydi))
                for (decimal d = enAz; d <= enCok; d += adim)
                {
                    g.DrawLine(izgara, alan.Left, Y(d), alan.Right, Y(d));
                    MetinYaz(g, Tema.KisaTutar(d), kucuk, Tema.IkincilMetin, new RectangleF(0, Y(d) - Tema.S(9), alan.Left - Tema.S(8), Tema.S(18)), StringAlignment.Far);
                }

            int etiketAdimi = Math.Max(1, (int)Math.Ceiling(_veri.Count / Math.Max(1f, alan.Width / Tema.S(64))));
            for (int i = 0; i < _veri.Count; i += etiketAdimi)
                MetinYaz(g, _veri[i].Tarih.ToString("d MMM", WebIzgara.Tr), kucuk, Tema.IkincilMetin,
                    new RectangleF(X(i) - Tema.S(32), alan.Bottom + Tema.S(4), Tema.S(64), Tema.S(20)), StringAlignment.Center);

            var noktalar = _veri.Select((v, i) => new PointF(X(i), Y(v.Kalan))).ToArray();
            if (noktalar.Length > 1)
            {
                using (var dolgu = new SolidBrush(Tema.Saydam(Tema.Bilgi, Tema.Karanlik ? 50 : 28)))
                    g.FillPolygon(dolgu, noktalar.Prepend(new PointF(noktalar[0].X, Y(0))).Append(new PointF(noktalar[^1].X, Y(0))).ToArray());
                using var kalem = new Pen(Tema.Bilgi, Tema.S(2f)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLines(kalem, noktalar);
            }

            int vurgu = _uzerinde >= 0 ? _uzerinde : _veri.Count - 1;
            var n = noktalar[vurgu];
            if (_uzerinde >= 0)
                using (var kilavuz = new Pen(Tema.IkincilMetin))
                    g.DrawLine(kilavuz, n.X, alan.Top, n.X, alan.Bottom);
            using (var halka = new SolidBrush(Tema.Kart))
                g.FillEllipse(halka, n.X - Tema.S(7f), n.Y - Tema.S(7f), Tema.S(14f), Tema.S(14f));
            using (var nokta = new SolidBrush(Tema.Bilgi))
                g.FillEllipse(nokta, n.X - Tema.S(5f), n.Y - Tema.S(5f), Tema.S(10f), Tema.S(10f));

            using var kalin = Tema.KalinYazi(9.5f);
            float w = Tema.S(130), ex = Math.Clamp(n.X - w / 2f, alan.Left, Math.Max(alan.Left, Width - w));
            MetinYaz(g, $"{_veri[vurgu].Kalan:N0} ₺", kalin, Tema.Metin, new RectangleF(ex, Math.Max(0, n.Y - Tema.S(30)), w, Tema.S(20)), StringAlignment.Center);
        }

        private int GunBul(Point p)
        {
            if (_veri.Count == 0 || !RectangleF.Inflate(Alan, Tema.S(8), Tema.S(8)).Contains(p)) return -1;
            return _veri.Count == 1 ? 0 : Math.Clamp((int)Math.Round((p.X - Alan.Left) / Alan.Width * (_veri.Count - 1)), 0, _veri.Count - 1);
        }

        protected override string? IpucuBul(Point p)
        {
            int i = GunBul(p);
            if (i < 0) return null;
            var v = _veri[i];
            return $"{v.Kalan:N2} ₺ kaldı\n{v.Tarih.ToString("d MMMM yyyy", WebIzgara.Tr)}  •  o gün harcanan {v.Harcanan:N2} ₺";
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = GunBul(e.Location);
            if (i != _uzerinde) { _uzerinde = i; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _uzerinde = -1; Invalidate(); base.OnMouseLeave(e); }
    }
}
