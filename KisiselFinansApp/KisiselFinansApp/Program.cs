using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using KisiselFinansApp.Services;
using KisiselFinansApp.Services.YapayZeka;
using KisiselFinansApp.UI;

namespace KisiselFinansApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
            WindowsFormsSettings.EnableFormSkins();
            WindowsFormsSettings.ForceDirectXPaint();
            UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Default);

            // Katmanlar burada birbirine bağlanır: arayüz yalnızca servis arayüzlerini (interface) tanır.
            IFinansServisi finansServisi = new FinansServisi();
            IKimlikServisi kimlikServisi = new KimlikServisi();
            IRaporServisi raporServisi = new RaporServisi(finansServisi);

            // Yapay zeka sağlayıcıları öncelik sırasıyla: önce yerel Ollama, yoksa Gemini (anahtar tanımlıysa).
            using var ollama = new OllamaSaglayici();
            using var gemini = new GeminiSaglayici();
            IButceAnalizServisi analizServisi = new ButceAnalizServisi(raporServisi, finansServisi,
                new IYapayZekaSaglayici[] { ollama, gemini });

            try
            {
                finansServisi.VeritabaniniHazirla();

                // Doğru şifre girilmeden ana pencere hiç oluşturulmaz.
                using var giris = new GirisFormu(kimlikServisi);
                if (giris.ShowDialog() != DialogResult.OK) return;
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _ = Task.Run(ollama.IsitAsync);

            Application.Run(new Form1(finansServisi, raporServisi, analizServisi, kimlikServisi));
        }
    }
}
