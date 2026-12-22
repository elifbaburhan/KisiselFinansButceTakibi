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
    }
}
