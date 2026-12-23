using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace KisiselFinansApp.UI.Bilesenler
{
    public sealed record GrafikDilimi(string Ad, decimal Tutar, Color? Renk = null);

    /// <summary>Halka (donut) grafik ve yanında açıklama listesi.</summary>
    public sealed class HalkaGrafik : KartIciCizim
    {
        private IReadOnlyList<GrafikDilimi> _dilimler = Array.Empty<GrafikDilimi>();

        public HalkaGrafik() => Dock = DockStyle.Fill;

        public string BosMetin { get; set; } = "Bu dönemde gider yok";
        public string OrtaBaslik { get; set; } = "Toplam gider";

        public IReadOnlyList<GrafikDilimi> Dilimler
        {
            get => _dilimler;
            set { _dilimler = value ?? Array.Empty<GrafikDilimi>(); Invalidate(); }
        }

        private Color DilimRengi(int i) => _dilimler[i].Renk ?? Tema.Palet[i % Tema.Palet.Length];

        protected override void Ciz(Graphics g)
        {
            decimal toplam = _dilimler.Sum(d => d.Tutar);
            using var kucuk = Tema.Yazi(9f);
            if (toplam <= 0)
            {
                MetinYaz(g, BosMetin, kucuk, Tema.IkincilMetin, ClientRectangle, StringAlignment.Center);
                return;
            }

            float cap = Math.Min(Height - Tema.S(10), Width * 0.48f);
            var halka = new RectangleF(Tema.S(6), (Height - cap) / 2f, cap, cap);
            float kalinlik = cap * 0.2f;
            float aci = -90f;

            for (int i = 0; i < _dilimler.Count; i++)
            {
                float sup = (float)(_dilimler[i].Tutar / toplam * 360m);
                using var kalem = new Pen(DilimRengi(i), kalinlik) { StartCap = LineCap.Flat, EndCap = LineCap.Flat };
                var ic = RectangleF.Inflate(halka, -kalinlik / 2f, -kalinlik / 2f);
                g.DrawArc(kalem, ic, aci + 0.8f, Math.Max(0.1f, sup - 1.6f));
                aci += sup;
            }

            using var buyuk = Tema.Yazi(13f, FontStyle.Bold);
            var orta = RectangleF.Inflate(halka, -kalinlik, -kalinlik);
            MetinYaz(g, Tema.KisaTutar(toplam) + " ₺", buyuk, Tema.Metin, new RectangleF(orta.X, orta.Y + orta.Height * 0.28f, orta.Width, orta.Height * 0.3f), StringAlignment.Center);
            MetinYaz(g, OrtaBaslik, kucuk, Tema.IkincilMetin, new RectangleF(orta.X, orta.Y + orta.Height * 0.55f, orta.Width, orta.Height * 0.2f), StringAlignment.Center);

            // Açıklama
            float x = halka.Right + Tema.S(22);
            float satir = Tema.S(26);
            int gosterilecek = Math.Min(_dilimler.Count, Math.Max(1, (int)(Height / satir)));
            float y = (Height - gosterilecek * satir) / 2f;
            using var adYazi = Tema.Yazi(9.5f);
            using var yuzdeYazi = Tema.KalinYazi(9.5f);
            for (int i = 0; i < gosterilecek; i++)
            {
                var d = _dilimler[i];
                using (var nokta = new SolidBrush(DilimRengi(i)))
                    g.FillEllipse(nokta, x, y + satir / 2f - Tema.S(5), Tema.S(10), Tema.S(10));
                float genislik = Width - x - Tema.S(16);
                MetinYaz(g, d.Ad, adYazi, Tema.Metin, new RectangleF(x + Tema.S(18), y, genislik - Tema.S(60), satir));
                MetinYaz(g, $"%{d.Tutar / toplam * 100m:0}", yuzdeYazi, Tema.IkincilMetin, new RectangleF(x, y, genislik, satir), StringAlignment.Far);
                y += satir;
            }
        }
    }

    public sealed record CubukVerisi(string Etiket, decimal Gelir, decimal Gider);

    /// <summary>Aylık gelir/gider karşılaştırmalı çubuk grafik.</summary>
    public sealed class CubukGrafik : KartIciCizim
    {
        private IReadOnlyList<CubukVerisi> _veri = Array.Empty<CubukVerisi>();

        public CubukGrafik() => Dock = DockStyle.Fill;

        public IReadOnlyList<CubukVerisi> Veri
        {
            get => _veri;
            set { _veri = value ?? Array.Empty<CubukVerisi>(); Invalidate(); }
        }

        protected override void Ciz(Graphics g)
        {
            using var kucuk = Tema.Yazi(8.5f);
            float sol = Tema.S(46), alt = Tema.S(28), ust = Tema.S(26);
            var alan = new RectangleF(sol, ust, Width - sol - Tema.S(8), Height - ust - alt);
            if (_veri.Count == 0 || alan.Height < 20) return;

            // Açıklama
            AciklamaCiz(g, kucuk, Width - Tema.S(170), Tema.S(2), Tema.Gelir, "Gelir");
            AciklamaCiz(g, kucuk, Width - Tema.S(90), Tema.S(2), Tema.Gider, "Gider");

            decimal enBuyuk = Math.Max(1m, _veri.Max(v => Math.Max(v.Gelir, v.Gider)));
            decimal adim = GuzelAdim(enBuyuk / 4m);
            decimal ustSinir = Math.Ceiling(enBuyuk / adim) * adim;

            using var izgara = new Pen(Tema.IzKaydi) { DashStyle = DashStyle.Dash };
            for (decimal d = 0; d <= ustSinir; d += adim)
            {
                float y = alan.Bottom - (float)(d / ustSinir) * alan.Height;
                g.DrawLine(izgara, alan.Left, y, alan.Right, y);
                MetinYaz(g, Tema.KisaTutar(d), kucuk, Tema.IkincilMetin, new RectangleF(0, y - Tema.S(9), sol - Tema.S(8), Tema.S(18)), StringAlignment.Far);
            }

            float grup = alan.Width / _veri.Count;
            float cubuk = Math.Min(Tema.S(22), grup * 0.28f);
            for (int i = 0; i < _veri.Count; i++)
            {
                float merkez = alan.Left + grup * i + grup / 2f;
                CubukCiz(g, merkez - cubuk - Tema.S(2), cubuk, _veri[i].Gelir, ustSinir, alan, Tema.Gelir, Tema.Renk("#34D399"));
                CubukCiz(g, merkez + Tema.S(2), cubuk, _veri[i].Gider, ustSinir, alan, Tema.Gider, Tema.Renk("#FB7185"));
                MetinYaz(g, _veri[i].Etiket, kucuk, Tema.IkincilMetin, new RectangleF(merkez - grup / 2f, alan.Bottom + Tema.S(4), grup, alt - Tema.S(4)), StringAlignment.Center);
            }
        }

        private static void CubukCiz(Graphics g, float x, float genislik, decimal deger, decimal ustSinir, RectangleF alan, Color r1, Color r2)
        {
            if (deger <= 0) return;
            float h = Math.Max(Tema.S(3), (float)(deger / ustSinir) * alan.Height);
            var r = new RectangleF(x, alan.Bottom - h, genislik, h);
            using var yol = Tema.YuvarlakDikdortgen(new RectangleF(r.X, r.Y, r.Width, r.Height + Tema.S(6)), Tema.S(6));
            var eski = g.Clip;
            g.SetClip(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 1));
            using (var firca = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), r2, r1, 90f))
                g.FillPath(firca, yol);
            g.Clip = eski;
        }

        private static void AciklamaCiz(Graphics g, Font yazi, float x, float y, Color renk, string metin)
        {
            using (var f = new SolidBrush(renk))
                g.FillPath(f, Tema.YuvarlakDikdortgen(new RectangleF(x, y + Tema.S(5), Tema.S(12), Tema.S(12)), Tema.S(3)));
            MetinYaz(g, metin, yazi, Tema.IkincilMetin, new RectangleF(x + Tema.S(17), y, Tema.S(60), Tema.S(22)));
        }

        internal static decimal GuzelAdim(decimal hamAdim)
        {
            if (hamAdim <= 0) return 1;
            double us = Math.Pow(10, Math.Floor(Math.Log10((double)hamAdim)));
            double oran = (double)hamAdim / us;
            double guzel = oran <= 1 ? 1 : oran <= 2 ? 2 : oran <= 5 ? 5 : 10;
            return (decimal)(guzel * us);
        }
    }

    public sealed record IlerlemeSatiri(string Baslik, decimal Deger, decimal Hedef, string SagMetin, Color? Renk = null);

    /// <summary>Etiketli, renkli ilerleme çubukları listesi (bütçe limitleri, kumbaralar).</summary>
    public sealed class IlerlemeListesi : KartIciCizim
    {
        private IReadOnlyList<IlerlemeSatiri> _satirlar = Array.Empty<IlerlemeSatiri>();

        public IlerlemeListesi() => Dock = DockStyle.Fill;

        public string BosMetin { get; set; } = "Gösterilecek kayıt yok";

        /// <summary>Satır yüksekliği (ölçeksiz piksel).</summary>
        public int SatirYuksekligi { get; set; } = 54;

        public IReadOnlyList<IlerlemeSatiri> Satirlar
        {
            get => _satirlar;
            set { _satirlar = value ?? Array.Empty<IlerlemeSatiri>(); Invalidate(); }
        }

        protected override void Ciz(Graphics g)
        {
            using var kucuk = Tema.Yazi(9f);
            if (_satirlar.Count == 0)
            {
                MetinYaz(g, BosMetin, kucuk, Tema.IkincilMetin, ClientRectangle, StringAlignment.Center);
                return;
            }

            using var baslikYazi = Tema.KalinYazi(10f);
            float satir = Tema.S(SatirYuksekligi);
            float y = Tema.S(2);
            foreach (var s in _satirlar)
            {
                if (y + satir > Height + Tema.S(10)) break;
                double yuzde = s.Hedef <= 0 ? 0 : (double)(s.Deger / s.Hedef * 100m);
                Color renk = s.Renk ?? Tema.SeviyeRengi(yuzde);

                MetinYaz(g, s.Baslik, baslikYazi, Tema.Metin, new RectangleF(0, y, Width * 0.55f, Tema.S(22)));
                MetinYaz(g, s.SagMetin, kucuk, Tema.IkincilMetin, new RectangleF(Width * 0.4f, y, Width * 0.6f - Tema.S(2), Tema.S(22)), StringAlignment.Far);

                var iz = new RectangleF(0, y + Tema.S(26), Width - Tema.S(2), Tema.S(10));
                using (var izFirca = new SolidBrush(Tema.IzKaydi))
                    g.FillPath(izFirca, Tema.YuvarlakDikdortgen(iz, iz.Height / 2f));
                float dolu = (float)Math.Clamp(yuzde / 100.0, 0, 1) * iz.Width;
                if (dolu > 0)
                {
                    var r = new RectangleF(iz.X, iz.Y, Math.Max(iz.Height, dolu), iz.Height);
                    using var firca = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y, r.Width + 2, r.Height), Tema.Karistir(renk, Color.White, 0.25f), renk, 0f);
                    g.FillPath(firca, Tema.YuvarlakDikdortgen(r, iz.Height / 2f));
                }
                y += satir;
            }
        }
    }

    /// <summary>Sohbet balonu: kullanıcı mesajları sağda renkli, asistan yanıtları solda.</summary>
    public sealed class SohbetBalonu : KartIciCizim
    {
        private readonly bool _kullanici;
        private readonly string _ust;

        public SohbetBalonu(string metin, bool kullanici, string ust)
        {
            Text = metin;
            _kullanici = kullanici;
            _ust = ust;
        }

        private float BalonGenislikOrani => 0.78f;

        public int YukseklikHesapla(int genislik)
        {
            using var yazi = Tema.Yazi(10f);
            int metinGenislik = (int)(genislik * BalonGenislikOrani) - Tema.S(28);
            var olcu = TextRenderer.MeasureText(Text, yazi, new Size(Math.Max(50, metinGenislik), int.MaxValue), TextFormatFlags.WordBreak);
            return olcu.Height + Tema.S(24) + Tema.S(22);
        }

        protected override void Ciz(Graphics g)
        {
            using var yazi = Tema.Yazi(10f);
            using var ustYazi = Tema.Yazi(8.5f);
            int maxGenislik = (int)(Width * BalonGenislikOrani);
            var olcu = TextRenderer.MeasureText(Text, yazi, new Size(maxGenislik - Tema.S(28), int.MaxValue), TextFormatFlags.WordBreak);
            float balonG = Math.Min(maxGenislik, olcu.Width + Tema.S(30));
            float x = _kullanici ? Width - balonG - Tema.S(4) : Tema.S(4);
            float ustY = Tema.S(2);

            MetinYaz(g, _ust, ustYazi, Tema.IkincilMetin, new RectangleF(x + Tema.S(4), ustY, Math.Max(balonG, Tema.S(220)), Tema.S(18)),
                _kullanici ? StringAlignment.Far : StringAlignment.Near);
            if (_kullanici)
            {
                // Sağa hizalı üst yazı balonun sağ kenarına otursun
            }

            var balon = new RectangleF(x, Tema.S(22), balonG, Height - Tema.S(26));
            using var yol = Tema.YuvarlakDikdortgen(balon, Tema.S(14));
            if (_kullanici)
            {
                using var firca = new LinearGradientBrush(balon, Tema.Vurgu1, Tema.Vurgu2, 20f);
                g.FillPath(firca, yol);
            }
            else
            {
                using var firca = new SolidBrush(Tema.IzKaydi);
                g.FillPath(firca, yol);
            }

            TextRenderer.DrawText(g, Text, yazi,
                Rectangle.Round(new RectangleF(balon.X + Tema.S(14), balon.Y + Tema.S(11), balon.Width - Tema.S(26), balon.Height - Tema.S(18))),
                _kullanici ? Color.White : Tema.Metin, TextFormatFlags.WordBreak);
        }
    }
}
