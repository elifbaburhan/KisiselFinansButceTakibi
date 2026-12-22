using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

namespace KisiselFinansApp
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
            WindowsFormsSettings.EnableFormSkins();
            WindowsFormsSettings.ForceDirectXPaint();
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, "Freshness");

            Application.Run(new Form1());
        }
    }
}
