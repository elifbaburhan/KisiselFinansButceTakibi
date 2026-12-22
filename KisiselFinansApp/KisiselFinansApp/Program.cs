using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using KisiselFinansApp.Services;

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
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, "Freshness");

            // Katmanlar burada birbirine bağlanır: arayüz yalnızca servis arayüzlerini (interface) tanır.
            IFinansServisi finansServisi = new FinansServisi();
            IRaporServisi raporServisi = new RaporServisi(finansServisi);

            try
            {
                finansServisi.VeritabaniniHazirla();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new Form1(finansServisi, raporServisi));
        }
    }
}
