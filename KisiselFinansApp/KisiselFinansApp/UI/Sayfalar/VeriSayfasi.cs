using System;
using System.IO;
using System.Windows.Forms;
using KisiselFinansApp.Data;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Dışa aktarma, yedek alma ve yedekten geri yükleme işlemlerinin toplandığı sayfa.</summary>
    public sealed class VeriSayfasi : SayfaTemeli
    {
        private readonly Kart _kartBilgi = new("Veritabanı");
        private readonly DevExpress.XtraEditors.LabelControl _lblBilgi;

        /// <summary>Excel aktarımı işlem tablosunun görünümünü kullandığı için kabuk tarafından bağlanır.</summary>
        public event EventHandler? ExcelIstendi;

        public VeriSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            var kutular = Tema.ZeminUygula(new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink });

            Kutu(kutular, "Excel'e Aktar", "Seçili dönemin işlemlerini biçimli bir .xlsx dosyasına kaydeder.",
                "#059669", "#34D399", SvgIkonlar.BeyazTablo, () => ExcelIstendi?.Invoke(this, EventArgs.Empty));
            Kutu(kutular, "CSV Olarak İndir", "Tüm işlemleri Excel / Google Sheets ile açılabilen CSV dosyasına yazar.",
                "#0284C7", "#38BDF8", SvgIkonlar.BeyazIndir, CsvAktar);
            Kutu(kutular, "Yedek Al (JSON)", "Tüm işlem kayıtlarının taşınabilir bir yedeğini oluşturur.",
                "#7C3AED", "#C084FC", SvgIkonlar.MenuVeri, JsonAktar);
            Kutu(kutular, "Yedekten Geri Yükle", "Daha önce alınmış JSON yedeğindeki işlemleri veritabanına ekler.",
                "#E11D48", "#FB923C", SvgIkonlar.BeyazYukle, JsonIceAktar);
            Kutu(kutular, "Şifre Değiştir", "Uygulamaya girerken sorulan şifreyi yeniler.",
                "#4F46E5", "#EC4899", SvgIkonlar.BeyazKilit, SifreDegistir);

            _lblBilgi = Etiket(string.Empty, 10f, ikincil: false);
            _lblBilgi.Dock = DockStyle.Fill;
            _lblBilgi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
            _lblBilgi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            _lblBilgi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
            _kartBilgi.Controls.Add(_lblBilgi);
            _kartBilgi.Dock = DockStyle.Top;
            _kartBilgi.Height = Tema.S(180);

            var bosluk = Tema.ZeminUygula(new Panel { Dock = DockStyle.Top, Height = Tema.S(8) });
            Govde.Controls.Add(_kartBilgi);
            Govde.Controls.Add(bosluk);
            Govde.Controls.Add(kutular);
        }

        public override string Baslik => "Veri & Yedek";
        public override string AltBaslik => "Verilerini dışa aktar, yedekle ve geri yükle";

        public override void Yenile()
        {
            string yol = FinansDbContext.VarsayilanDbYolu;
            var dosya = new FileInfo(yol);
            int islemSayisi = Baglam.Finans.IslemleriGetir().Count;
            int hesapSayisi = Baglam.Finans.HesaplariGetir().Count;
            _lblBilgi.Text =
                $"Motor: SQLite (Entity Framework Core)\n" +
                $"Dosya: {yol}\n" +
                $"Boyut: {(dosya.Exists ? dosya.Length / 1024.0 : 0):N1} KB   •   {islemSayisi} işlem   •   {hesapSayisi} hesap\n" +
                "Not: Veritabanı dosyası (.db) GitHub'a yüklenmez; .gitignore ile hariç tutulur.";
        }

        private void Kutu(FlowLayoutPanel hedef, string baslik, string aciklama, string r1, string r2, DevExpress.Utils.Svg.SvgImage ikon, Action eylem)
        {
            var k = new IslemKutusu(baslik, aciklama, Tema.Renk(r1), Tema.Renk(r2), ikon);
            k.Click += (_, _) => eylem();
            hedef.Controls.Add(k);
        }

        private void SifreDegistir()
        {
            using var dlg = new SifreDialogu(Baglam);
            if (dlg.ShowDialog(Baglam.AnaForm) == DialogResult.OK)
                Baglam.Bildir("Şifre değiştirildi", "Bir sonraki girişte yeni şifreni kullan.");
        }

        private void CsvAktar()
        {
            using var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "finans_verileri.csv" };
            if (dlg.ShowDialog(Baglam.AnaForm) != DialogResult.OK) return;
            if (Baglam.Guvenli(() => Baglam.Rapor.CsvDisaAktar(dlg.FileName)))
                Baglam.Bildir("CSV hazır", Path.GetFileName(dlg.FileName));
        }

        private void JsonAktar()
        {
            using var dlg = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = $"finans_yedek_{DateTime.Today:yyyyMMdd}.json" };
            if (dlg.ShowDialog(Baglam.AnaForm) != DialogResult.OK) return;
            if (Baglam.Guvenli(() => Baglam.Rapor.JsonDisaAktar(dlg.FileName)))
                Baglam.Bildir("Yedek alındı", Path.GetFileName(dlg.FileName));
        }

        private void JsonIceAktar()
        {
            using var dlg = new OpenFileDialog { Filter = "JSON (*.json)|*.json" };
            if (dlg.ShowDialog(Baglam.AnaForm) != DialogResult.OK) return;
            int adet = 0;
            if (!Baglam.Guvenli(() => adet = Baglam.Finans.JsonIceAktar(dlg.FileName))) return;
            Baglam.VeriDegistiBildir();
            Baglam.Bildir("Geri yükleme tamam", $"{adet} kayıt içe aktarıldı.");
        }
    }
}
