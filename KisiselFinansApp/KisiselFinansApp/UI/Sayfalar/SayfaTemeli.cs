using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using KisiselFinansApp.Services;
using KisiselFinansApp.Services.YapayZeka;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    public enum BildirimTuru { Basari, Bilgi, Uyari }

    /// <summary>
    /// Sayfaların ortak kullandığı servisler ve seçili dönem. Sayfalar birbirini tanımaz;
    /// veri değişince <see cref="VeriDegisti"/>, dönem değişince <see cref="DonemDegisti"/> olayı yayılır.
    /// </summary>
    public sealed class UygulamaBaglami
    {
        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public UygulamaBaglami(IFinansServisi finans, IRaporServisi rapor, IButceAnalizServisi analiz, IKimlikServisi kimlik, Form anaForm)
        {
            Finans = finans ?? throw new ArgumentNullException(nameof(finans));
            Rapor = rapor ?? throw new ArgumentNullException(nameof(rapor));
            Analiz = analiz ?? throw new ArgumentNullException(nameof(analiz));
            Kimlik = kimlik ?? throw new ArgumentNullException(nameof(kimlik));
            AnaForm = anaForm;
            Ay = DateTime.Today.Month;
            Yil = DateTime.Today.Year;
        }

        public IFinansServisi Finans { get; }
        public IRaporServisi Rapor { get; }
        public IButceAnalizServisi Analiz { get; }
        public IKimlikServisi Kimlik { get; }
        public Form AnaForm { get; }

        public int Ay { get; private set; }
        public int Yil { get; private set; }
        public DateTime DonemBasi => new(Yil, Ay, 1);
        public DateTime DonemSonu => DonemBasi.AddMonths(1).AddDays(-1);
        public string DonemAdi => Tr.TextInfo.ToTitleCase(DonemBasi.ToString("MMMM yyyy", Tr));

        public event EventHandler? DonemDegisti;
        public event EventHandler? VeriDegisti;

        /// <summary>Kabuk (ana form) tarafından bağlanır: bildirim balonu gösterir.</summary>
        public Action<string, string, BildirimTuru>? BildirimGosterici { get; set; }

        /// <summary>Kabuk tarafından bağlanır: işlem ekleme/düzenleme penceresini açar.</summary>
        public Func<int?, bool>? IslemPenceresiAcici { get; set; }

        /// <summary>Kabuk tarafından bağlanır: menüde başka bir sayfaya geçer.</summary>
        public Action<string>? SayfayaGit { get; set; }

        public void DonemAyarla(int ay, int yil)
        {
            if (ay == Ay && yil == Yil) return;
            Ay = ay;
            Yil = yil;
            DonemDegisti?.Invoke(this, EventArgs.Empty);
        }

        public void VeriDegistiBildir() => VeriDegisti?.Invoke(this, EventArgs.Empty);

        public void Bildir(string baslik, string mesaj, BildirimTuru tur = BildirimTuru.Basari) =>
            BildirimGosterici?.Invoke(baslik, mesaj, tur);

        public bool IslemPenceresiAc(int? id = null) => IslemPenceresiAcici?.Invoke(id) ?? false;

        /// <summary>Hata yakalayıp kullanıcıya anlaşılır mesaj gösterir. Başarılıysa true döner.</summary>
        public bool Guvenli(Action eylem)
        {
            try
            {
                eylem();
                return true;
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(AnaForm, ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }
    }

    /// <summary>
    /// Tüm sayfaların soyut temeli. Her sayfa kendi başlığını ve veriyi nasıl yenileyeceğini bilir (çok biçimlilik).
    /// Kabuk yalnızca bu tipi tanır; yeni bir sayfa eklemek kabuğu değiştirmeyi gerektirmez.
    /// </summary>
    public abstract class SayfaTemeli : XtraUserControl
    {
        protected SayfaTemeli(UygulamaBaglami baglam)
        {
            Baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
            Dock = DockStyle.Fill;
            Govde = Tema.ZeminUygula(new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Tema.S(18), Tema.S(10), Tema.S(18), Tema.S(14)),
                AutoScroll = true
            });
            Controls.Add(Govde);
        }

        protected UygulamaBaglami Baglam { get; }

        /// <summary>Sayfa içeriğinin yerleştirileceği, tema renginde kaydırılabilir alan.</summary>
        protected Panel Govde { get; }

        public abstract string Baslik { get; }
        public abstract string AltBaslik { get; }

        /// <summary>Sayfada tek satırlık harcama girişi varsa üst çubuktaki düğme yalnızca taksitli giriş için sunulur.</summary>
        public virtual bool HizliGirisVar => false;

        /// <summary>Veriler değişti ama sayfa görünür değilse, gösterildiğinde yenilenmesi için işaretlenir.</summary>
        public bool YenilenmeliMi { get; set; } = true;

        /// <summary>Sayfanın verilerini servislerden tekrar yükler.</summary>
        public abstract void Yenile();

        /// <summary>Sayfa ekrana geldiğinde çağrılır.</summary>
        public virtual void Gosterildi()
        {
            if (!YenilenmeliMi) return;
            YenilenmeliMi = false;
            Baglam.Guvenli(Yenile);
        }

        // ---- Düzen yardımcıları ----

        protected static TableLayoutPanel Izgara(int sutun, int satir)
        {
            var t = Tema.ZeminUygula(new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = sutun, RowCount = satir, Margin = Padding.Empty });
            return t;
        }

        protected static LabelControl Etiket(string metin, float boyut = 9f, bool ikincil = true)
        {
            var l = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Vertical, Dock = DockStyle.Top, Padding = new Padding(0, Tema.S(8), 0, Tema.S(4)) };
            l.Appearance.Font = Tema.Yazi(boyut);
            l.Appearance.Options.UseFont = true;
            if (ikincil)
            {
                l.Appearance.ForeColor = Tema.IkincilMetin;
                l.Appearance.Options.UseForeColor = true;
                Tema.Degisti += (_, _) => l.Appearance.ForeColor = Tema.IkincilMetin;
            }
            return l;
        }

        /// <summary>Kart içinde, üstten alta dizilen bir form oluşturur (etiket + editör çiftleri).</summary>
        protected static FlowLayoutPanel FormAkisi()
        {
            return Tema.ZeminUygula(new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            }, kart: true);
        }

        protected static void AlanEkle(FlowLayoutPanel akis, string etiket, Control editor)
        {
            int genislik = Tema.S(300);
            var l = Etiket(etiket, 9f);
            l.Dock = DockStyle.None;
            l.AutoSizeMode = LabelAutoSizeMode.None;
            l.Padding = Padding.Empty;
            l.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Bottom;
            l.Width = genislik;
            l.Height = Tema.S(26);
            l.Margin = new Padding(0, Tema.S(4), 0, Tema.S(2));
            editor.Width = genislik;
            editor.Margin = new Padding(0, 0, 0, Tema.S(4));
            akis.Controls.Add(l);
            akis.Controls.Add(editor);
            akis.SizeChanged += (_, _) =>
            {
                int w = Math.Max(Tema.S(160), akis.ClientSize.Width - Tema.S(8));
                l.Width = w;
                editor.Width = w;
            };
        }

        protected static void EditorYazisi(BaseEdit editor, float boyut = 10f)
        {
            editor.Properties.Appearance.Font = Tema.Yazi(boyut);
            editor.Properties.Appearance.Options.UseFont = true;
        }
    }
}
