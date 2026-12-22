using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace KisiselFinansApp.UI.Bilesenler
{
    /// <summary>Uygulamanın renk paleti ve çizim yardımcıları. Açık/karanlık mod burada değişir.</summary>
    public static class Tema
    {
        public static event EventHandler? Degisti;

        public static bool Karanlik { get; private set; }

        public static void KaranlikAyarla(bool karanlik)
        {
            if (Karanlik == karanlik) return;
            Karanlik = karanlik;
            Degisti?.Invoke(null, EventArgs.Empty);
        }

        // Yüzeyler
        public static Color Zemin => Karanlik ? Renk("#17171C") : Renk("#F3F5FB");
        public static Color Kart => Karanlik ? Renk("#24242B") : Color.White;
        public static Color KartKenar => Karanlik ? Renk("#33333C") : Renk("#E7EAF3");
        public static Color Metin => Karanlik ? Renk("#ECEEF6") : Renk("#1E2235");
        public static Color IkincilMetin => Karanlik ? Renk("#A0A3B5") : Renk("#6B7290");
        public static Color IzKaydi => Karanlik ? Renk("#34343E") : Renk("#EEF0F7");

        /// <summary>Panelin arka planını tema rengine bağlar; tema değişince kendini günceller.</summary>
        public static T ZeminUygula<T>(T kontrol, bool kart = false) where T : System.Windows.Forms.Control
        {
            void Uygula() => kontrol.BackColor = kart ? Kart : Zemin;
            Uygula();
            EventHandler isleyici = (_, _) => { if (!kontrol.IsDisposed) Uygula(); };
            Degisti += isleyici;
            kontrol.Disposed += (_, _) => Degisti -= isleyici;
            return kontrol;
        }

        // Kenar menü
        public static Color MenuUst => Renk("#1E1B4B");
        public static Color MenuAlt => Renk("#3B1D6E");
        public static Color MenuMetin => Renk("#C9CBEF");

        // Vurgu ve anlam renkleri
        public static readonly Color Vurgu1 = Renk("#7C3AED");
        public static readonly Color Vurgu2 = Renk("#EC4899");
        public static readonly Color Gelir = Renk("#10B981");
        public static readonly Color Gider = Renk("#F43F5E");
        public static readonly Color Uyari = Renk("#F59E0B");
        public static readonly Color Bilgi = Renk("#6366F1");

        /// <summary>Grafik ve kategori renkleri.</summary>
        public static readonly Color[] Palet =
        {
            Renk("#6366F1"), Renk("#EC4899"), Renk("#10B981"), Renk("#F59E0B"),
            Renk("#06B6D4"), Renk("#8B5CF6"), Renk("#EF4444"), Renk("#14B8A6"),
            Renk("#F97316"), Renk("#3B82F6")
        };

        /// <summary>Aynı ad her zaman aynı rengi alır (kategori noktaları için).</summary>
        public static Color AdaGoreRenk(string ad)
        {
            unchecked
            {
                int h = 17;
                foreach (char c in ad ?? string.Empty) h = h * 31 + c;
                return Palet[Math.Abs(h % Palet.Length)];
            }
        }

        /// <summary>Kullanım yüzdesine göre yeşil / turuncu / kırmızı.</summary>
        public static Color SeviyeRengi(double yuzde) =>
            yuzde >= 90 ? Gider : yuzde >= 75 ? Uyari : Gelir;

        // Ölçekleme (yüksek DPI ekranlar için)
        public static float OlcekKatsayisi { get; } = HesaplaOlcek();

        public static int S(int piksel) => (int)Math.Round(piksel * OlcekKatsayisi);
        public static float S(float piksel) => piksel * OlcekKatsayisi;

        private static float HesaplaOlcek()
        {
            try
            {
                using var g = Graphics.FromHwnd(IntPtr.Zero);
                return g.DpiX / 96f;
            }
            catch
            {
                return 1f;
            }
        }

        // Yazı tipleri
        public static Font Yazi(float boyut, FontStyle stil = FontStyle.Regular) => new("Segoe UI", boyut, stil);
        public static Font KalinYazi(float boyut) => new("Segoe UI Semibold", boyut);

        // Çizim yardımcıları
        public static Color Renk(string hex) => ColorTranslator.FromHtml(hex);

        public static Color Saydam(Color c, int alfa) => Color.FromArgb(alfa, c);

        public static Color Karistir(Color a, Color b, float oran) => Color.FromArgb(
            (int)(a.R + (b.R - a.R) * oran),
            (int)(a.G + (b.G - a.G) * oran),
            (int)(a.B + (b.B - a.B) * oran));

        public static GraphicsPath YuvarlakDikdortgen(RectangleF r, float yaricap)
        {
            var yol = new GraphicsPath();
            float d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            if (d <= 0)
            {
                yol.AddRectangle(r);
                return yol;
            }
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        /// <summary>Tutarı kısaltır: 12.500 → 12,5 bin; 1.250.000 → 1,25 mn.</summary>
        public static string KisaTutar(decimal tutar)
        {
            decimal m = Math.Abs(tutar);
            string isaret = tutar < 0 ? "-" : string.Empty;
            if (m >= 1_000_000m) return $"{isaret}{m / 1_000_000m:0.##} mn";
            if (m >= 1_000m) return $"{isaret}{m / 1_000m:0.#} bin";
            return $"{isaret}{m:0}";
        }
    }
}
