using System.IO;
using System.Text;
using DevExpress.Utils.Svg;

namespace KisiselFinansApp.UI
{
    /// <summary>
    /// Ribbon ve butonlarda kullanılan basit SVG ikonlar.
    /// Renk sınıfları (Blue, Green, Red, Yellow, Black) DevExpress skin paletine
    /// uyduğu için ikonlar açık/karanlık temada otomatik renk değiştirir.
    /// </summary>
    internal static class SvgIkonlar
    {
        private const string Stil =
            "<style type=\"text/css\">.Black{fill:#727272;}.Blue{fill:#1177D7;}.Green{fill:#039C23;}.Red{fill:#D11C1C;}.Yellow{fill:#FFB115;}</style>";

        private static SvgImage Olustur(string govde)
        {
            string svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 32 32\">{Stil}{govde}</svg>";
            using var akis = new MemoryStream(Encoding.UTF8.GetBytes(svg));
            return SvgImage.FromStream(akis);
        }

        public static SvgImage Ekle => Olustur(
            "<path class=\"Green\" d=\"M14 4h4v10h10v4H18v10h-4V18H4v-4h10z\"/>");

        public static SvgImage Kaydet => Olustur(
            "<path class=\"Blue\" fill-rule=\"evenodd\" d=\"M4 4h19l5 5v19H4zM8 6v7h14V6zM10 18v8h12v-8z\"/>");

        public static SvgImage Sil => Olustur(
            "<path class=\"Red\" d=\"M12 2h8v2h7v3H5V4h7zM7 9h18l-2 19H9z\"/>");

        public static SvgImage Temizle => Olustur(
            "<path class=\"Black\" d=\"M8 5.2 5.2 8l8 8-8 8L8 26.8l8-8 8 8 2.8-2.8-8-8 8-8L24 5.2l-8 8z\"/>");

        public static SvgImage Yenile => Olustur(
            "<path class=\"Blue\" d=\"M16 4a12 12 0 1 0 12 12h-4a8 8 0 1 1-2.34-5.66L18 14h10V4l-3.86 3.86A11.96 11.96 0 0 0 16 4z\"/>");

        public static SvgImage Takvim => Olustur(
            "<path class=\"Black\" fill-rule=\"evenodd\" d=\"M9 3h2v3h10V3h2v3h3a2 2 0 0 1 2 2v18a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h3zM6 12v14h20V12z\"/>" +
            "<path class=\"Blue\" d=\"M8 14h6v6H8z\"/>");

        public static SvgImage Otomasyon => Olustur(
            "<path class=\"Green\" d=\"M16 4a12 12 0 1 0 12 12h-4a8 8 0 1 1-2.34-5.66L18 14h10V4l-3.86 3.86A11.96 11.96 0 0 0 16 4z\"/>");

        public static SvgImage Belge => Olustur(
            "<path class=\"Black\" fill-rule=\"evenodd\" d=\"M7 2h12l7 7v21H7zM9 4v24h15V10h-6V4z\"/>" +
            "<path class=\"Green\" d=\"M11 14h11v2H11zm0 4h11v2H11zm0 4h11v2H11z\"/>");

        public static SvgImage Excel => Olustur(
            "<path class=\"Green\" d=\"M4 6h24v20H4z\"/>" +
            "<path fill=\"#FFFFFF\" d=\"m10 10 2.6 0 2.4 4 2.4-4 2.6 0-3.7 6 3.7 6h-2.6L15 18l-2.4 4H10l3.7-6z\"/>");

        public static SvgImage KlasorAc => Olustur(
            "<path class=\"Yellow\" d=\"M2 7h10l3 3h15v18H2z\"/>");

        public static SvgImage Yazdir => Olustur(
            "<path class=\"Black\" fill-rule=\"evenodd\" d=\"M8 2h16v8H8zM4 12h24v10h-4v8H8v-8H4zM10 20v8h12v-8z\"/>");

        public static SvgImage YapayZeka => Olustur(
            "<path class=\"Blue\" d=\"M14 3l2.2 6.3L22.5 11.5l-6.3 2.2L14 20l-2.2-6.3L5.5 11.5l6.3-2.2z\"/>" +
            "<path class=\"Yellow\" d=\"M24 17l1.3 3.7L29 22l-3.7 1.3L24 27l-1.3-3.7L19 22l3.7-1.3z\"/>" +
            "<path class=\"Green\" d=\"M8 21l.9 2.6 2.6.9-2.6.9L8 28l-.9-2.6-2.6-.9 2.6-.9z\"/>");

        public static SvgImage Sohbet => Olustur(
            "<path class=\"Blue\" d=\"M4 5h24v16H13l-6 6v-6H4z\"/>" +
            "<path fill=\"#FFFFFF\" d=\"M9 11h14v2H9zm0 4h9v2H9z\"/>");

        public static SvgImage Tema => Olustur(
            "<path class=\"Black\" fill-rule=\"evenodd\" d=\"M16 3a13 13 0 1 0 0 26 13 13 0 0 0 0-26zm0 2v22a11 11 0 0 1 0-22z\"/>");

        // ---- Sabit renkli ikonlar (kenar menü, özet kartları, üst çubuk) ----
        // Bunlar skin paletine bağlı değildir; renkli zemin üzerinde beyaz kalırlar.

        private static SvgImage Dolgu(string yol, string renk = "#FFFFFF", bool tekCift = false) => Olustur(
            $"<path fill=\"{renk}\"{(tekCift ? " fill-rule=\"evenodd\"" : string.Empty)} d=\"{yol}\"/>");

        private const string YolPano = "M4 4h11v13H4zM17 4h11v8H17zM17 14h11v14H17zM4 19h11v9H4z";
        private const string YolIslemler = "M6 7h16l-4-4 2-2 8 8-8 8-2-2 4-4H6zM26 21H10l4-4-2-2-8 8 8 8 2-2-4-4h16z";
        private const string YolKart = "M3 7h26v18H3zM3 11h26v3H3zM7 18h7v3H7z";
        private const string YolPasta = "M15 4A12 12 0 1 0 27 16H15zM17 2v12h12A12 12 0 0 0 17 2z";
        private const string YolPara = "M16 3C9.4 3 5 5 5 8s4.4 5 11 5 11-2 11-5-4.4-5-11-5zM5 12v4c0 3 4.4 5 11 5s11-2 11-5v-4c0 3-4.4 5-11 5S5 15 5 12zM5 20v4c0 3 4.4 5 11 5s11-2 11-5v-4c0 3-4.4 5-11 5S5 23 5 20z";
        private const string YolTekrar = "M16 4a12 12 0 1 0 12 12h-4a8 8 0 1 1-2.34-5.66L18 14h10V4l-3.86 3.86A11.96 11.96 0 0 0 16 4z";
        private const string YolYildiz = "M14 3l2.2 6.3L22.5 11.5l-6.3 2.2L14 20l-2.2-6.3L5.5 11.5l6.3-2.2zM24 17l1.3 3.7L29 22l-3.7 1.3L24 27l-1.3-3.7L19 22l3.7-1.3zM8 21l.9 2.6 2.6.9-2.6.9L8 28l-.9-2.6-2.6-.9 2.6-.9z";
        private const string YolVeritabani = "M16 3c-6 0-11 2-11 4.5S10 12 16 12s11-2 11-4.5S22 3 16 3zM5 11v5c0 2.5 5 4.5 11 4.5s11-2 11-4.5v-5c0 2.5-5 4.5-11 4.5S5 13.5 5 11zM5 19.5v5C5 27 10 29 16 29s11-2 11-4.5v-5c0 2.5-5 4.5-11 4.5S5 22 5 19.5z";
        private const string YolYukari = "M16 4l10 10-3 3-5-5v16h-4V12l-5 5-3-3z";
        private const string YolAsagi = "M16 28 6 18l3-3 5 5V4h4v16l5-5 3 3z";
        private const string YolYuzde = "M8 26 24 6l2.5 2L10.5 28zM10 5a4 4 0 1 1 0 8 4 4 0 0 1 0-8zM22 19a4 4 0 1 1 0 8 4 4 0 0 1 0-8z";
        private const string YolTakvim = "M9 3h2v3h10V3h2v3h3a2 2 0 0 1 2 2v18a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h3zM6 12v14h20V12zM8 14h6v6H8z";
        private const string YolArti = "M14 5h4v9h9v4h-9v9h-4v-9H5v-4h9z";
        private const string YolAy = "M20 4a12 12 0 1 0 8 19A10 10 0 0 1 20 4z";
        private const string YolGunes = "M16 10a6 6 0 1 1 0 12 6 6 0 0 1 0-12zM15 2h2v5h-2zM15 25h2v5h-2zM2 15h5v2H2zM25 15h5v2h-5zM6 7.4 7.4 6l3.5 3.5-1.4 1.4zM21.1 22.5l1.4-1.4 3.5 3.5-1.4 1.4zM6 24.6l3.5-3.5 1.4 1.4L7.4 26zM21.1 9.5l3.5-3.5L26 7.4l-3.5 3.5z";
        private const string YolIndir = "M14 3h4v13l5-5 3 3-10 10L6 14l3-3 5 5zM4 26h24v3H4z";
        private const string YolYukle = "M14 22h4V9l5 5 3-3L16 1 6 11l3 3 5-5zM4 26h24v3H4z";
        private const string YolTablo = "M4 5h24v22H4zM6 11v5h6v-5zm8 0v5h12v-5zM6 18v7h6v-7zm8 0v7h12v-7z";
        private const string YolCop = "M12 2h8v2h7v3H5V4h7zM7 9h18l-2 19H9z";

        public static SvgImage MenuPano => Dolgu(YolPano);
        public static SvgImage MenuIslemler => Dolgu(YolIslemler);
        public static SvgImage MenuHesaplar => Dolgu(YolKart, tekCift: true);
        public static SvgImage MenuTablo => Dolgu(YolTablo, tekCift: true);
        public static SvgImage MenuCuzdan => Dolgu("M4 6h20v4h4v17H4zM6.5 10v14.5h19v-5H18v-5h7.5V10zM20 16h2.5v2H20z", tekCift: true);
        public static SvgImage BeyazKilit => Dolgu("M9 13V10a7 7 0 0 1 14 0v3h3v16H6V13zM12 13h8v-3a4 4 0 0 0-8 0zM14.5 18v6h3v-6z", tekCift: true);
        public static SvgImage MenuButce => Dolgu(YolPasta);
        public static SvgImage MenuKumbara => Dolgu(YolPara);
        public static SvgImage MenuSabit => Dolgu(YolTekrar);
        public static SvgImage MenuAsistan => Dolgu(YolYildiz);
        public static SvgImage MenuVeri => Dolgu(YolVeritabani);

        public static SvgImage BeyazYukari => Dolgu(YolYukari);
        public static SvgImage BeyazAsagi => Dolgu(YolAsagi);
        public static SvgImage BeyazCuzdan => Dolgu(YolKart, tekCift: true);
        public static SvgImage BeyazYuzde => Dolgu(YolYuzde);
        public static SvgImage BeyazTakvim => Dolgu(YolTakvim, tekCift: true);
        public static SvgImage BeyazArti => Dolgu(YolArti);
        public static SvgImage BeyazIndir => Dolgu(YolIndir);
        public static SvgImage BeyazYukle => Dolgu(YolYukle);
        public static SvgImage BeyazTablo => Dolgu(YolTablo, tekCift: true);
        public static SvgImage BeyazYildiz => Dolgu(YolYildiz);
        public static SvgImage BeyazTekrar => Dolgu(YolTekrar);
        public static SvgImage BeyazPara => Dolgu(YolPara);
        public static SvgImage BeyazCop => Dolgu(YolCop);
        public static SvgImage BeyazKaydet => Dolgu("M4 4h19l5 5v19H4zM8 6v7h14V6zM10 18v8h12v-8z", tekCift: true);
        public static SvgImage BeyazGonder => Olustur(
            "<path fill=\"#FFFFFF\" d=\"M3 15 29 3 21 29l-5-10z\"/>");

        public static SvgImage BildirimBasari => Dolgu("M3 16a13 13 0 1 1 26 0 13 13 0 0 1-26 0zm10.5 6.5 10-10-2.1-2.1-7.9 7.9-3.9-3.9-2.1 2.1z", "#10B981", tekCift: true);
        public static SvgImage BildirimBilgi => Dolgu("M3 16a13 13 0 1 1 26 0 13 13 0 0 1-26 0zM14.5 8h3v3h-3zm0 5h3v11h-3z", "#6366F1", tekCift: true);
        public static SvgImage BildirimUyari => Dolgu("M16 3 30 28H2zM14.5 11h3v9h-3zm0 11h3v3h-3z", "#F59E0B", tekCift: true);

        public static SvgImage GriAy => Dolgu(YolAy, "#7C7F96");
        public static SvgImage SariGunes => Dolgu(YolGunes, "#F59E0B");
    }
}
