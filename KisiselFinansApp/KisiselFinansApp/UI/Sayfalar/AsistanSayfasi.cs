using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Yapay zeka destekli bütçe analizi ve soru-cevap (sohbet) sayfası.</summary>
    public sealed class AsistanSayfasi : SayfaTemeli
    {
        private static readonly string[] OrnekSorular =
        {
            "Bu ay en çok nereye harcadım?",
            "Hangi limit risk altında?",
            "Nasıl tasarruf edebilirim?"
        };

        private readonly Panel _sohbet;
        private readonly TextEdit _txtSoru = new();
        private readonly RenkliButon _btnGonder = new("Gönder", Tema.Vurgu1, Tema.Vurgu2, SvgIkonlar.BeyazGonder) { KartUzerinde = true };
        private readonly RenkliButon _btnAnaliz = new("Bütçemi Analiz Et", Tema.Renk("#4F46E5"), Tema.Renk("#EC4899"), SvgIkonlar.BeyazYildiz);
        private readonly MarqueeProgressBarControl _ilerleme = new();
        private readonly LabelControl _lblDurum;
        private readonly Kart _kart = new("Bütçe Asistanı");
        private CancellationTokenSource _iptal = new();
        private bool _ilkAcilis = true;

        public AsistanSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            _sohbet = Tema.ZeminUygula(new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 0, Tema.S(8), 0) }, kart: true);
            _sohbet.Resize += (_, _) => BalonlariBoyutla();

            // Üst araç satırı
            _btnAnaliz.Dock = DockStyle.Left;
            _btnAnaliz.Click += async (_, _) => await AnalizYapAsync();
            _lblDurum = Etiket("Yanıtlar yalnızca bu uygulamadaki verilere dayanır. Yatırım tavsiyesi verilmez.", 9f);
            _lblDurum.Dock = DockStyle.Fill;
            _lblDurum.Padding = new Padding(Tema.S(16), Tema.S(11), 0, 0);
            var ust = Tema.ZeminUygula(new Panel { Dock = DockStyle.Top, Height = Tema.S(52), Padding = new Padding(Tema.S(8), Tema.S(2), 0, Tema.S(10)) });
            ust.Controls.Add(_lblDurum);
            ust.Controls.Add(_btnAnaliz);

            // Alt giriş alanı
            var ornekler = Tema.ZeminUygula(new FlowLayoutPanel { Dock = DockStyle.Top, Height = Tema.S(40), WrapContents = false }, kart: true);
            foreach (string ornek in OrnekSorular)
            {
                var b = new SekmeSecici(new[] { ornek }, new[] { Tema.Vurgu1 }) { KartUzerinde = true, SeciliIndeks = 0 };
                using (var y = Tema.KalinYazi(9.5f))
                    b.Width = TextRenderer.MeasureText(ornek, y).Width + Tema.S(30);
                b.Margin = new Padding(0, 0, Tema.S(8), 0);
                b.Click += async (_, _) => { _txtSoru.Text = ornek; await SoruSorAsync(); };
                ornekler.Controls.Add(b);
            }

            _txtSoru.Dock = DockStyle.Fill;
            _txtSoru.Properties.NullValuePrompt = "Bütçen hakkında bir soru yaz ve Enter'a bas...";
            _txtSoru.Properties.NullValuePromptShowForEmptyValue = true;
            _txtSoru.Properties.MaxLength = 500;
            _txtSoru.Properties.AutoHeight = false;
            EditorYazisi(_txtSoru, 10.5f);
            _txtSoru.KeyDown += async (_, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                await SoruSorAsync();
            };
            _btnGonder.Dock = DockStyle.Right;
            _btnGonder.Click += async (_, _) => await SoruSorAsync();
            var giris = Tema.ZeminUygula(new Panel { Dock = DockStyle.Top, Height = Tema.S(46), Padding = new Padding(0, Tema.S(4), 0, 0) }, kart: true);
            giris.Controls.Add(_txtSoru);
            giris.Controls.Add(Tema.ZeminUygula(new Panel { Dock = DockStyle.Right, Width = Tema.S(10) }, kart: true));
            giris.Controls.Add(_btnGonder);

            _ilerleme.Dock = DockStyle.Top;
            _ilerleme.Height = Tema.S(5);
            _ilerleme.Visible = false;

            var alt = Tema.ZeminUygula(new Panel { Dock = DockStyle.Bottom, Height = Tema.S(104), Padding = new Padding(0, Tema.S(8), 0, 0) }, kart: true);
            alt.Controls.Add(giris);
            alt.Controls.Add(ornekler);
            alt.Controls.Add(_ilerleme);

            _kart.Controls.Add(_sohbet);
            _kart.Controls.Add(alt);
            Govde.Controls.Add(_kart);
            Govde.Controls.Add(ust);

            BalonEkle("Merhaba! Ben bütçe asistanın. Bu dönemki gelir-giderlerini, limitlerini ve hesaplarını inceleyip " +
                      "sorularını yanıtlayabilirim. Aşağıdaki örneklerden birine tıklayabilir ya da kendi sorunu yazabilirsin.", false, "Asistan");
        }

        public override string Baslik => "Yapay Zeka Asistanı";
        public override string AltBaslik => $"{Baglam.DonemAdi} verilerine göre analiz ve öneriler";

        public override void Yenile()
        {
            _kart.SagBilgi = $"Dönem: {Baglam.DonemAdi}";
            _kart.Invalidate();
        }

        public override async void Gosterildi()
        {
            base.Gosterildi();
            _txtSoru.Focus();
            if (!_ilkAcilis) return;
            _ilkAcilis = false;
            await AnalizYapAsync();
        }

        private async Task AnalizYapAsync()
        {
            await CalistirAsync("Bütçe analizi hazırlanıyor... (ilk yanıt model yüklenirken biraz sürebilir)", async iptal =>
            {
                BalonEkle($"{Baglam.DonemAdi} bütçemi analiz eder misin?", true, "Sen");
                var rapor = await Baglam.Analiz.AylikAnalizVeOneriUretAsync(Baglam.Ay, Baglam.Yil, iptal);

                var sb = new StringBuilder();
                sb.AppendLine(rapor.Ozet);
                if (!string.IsNullOrWhiteSpace(rapor.YapayZekaYorumu))
                {
                    sb.AppendLine();
                    sb.AppendLine(rapor.YapayZekaYorumu.Trim());
                }
                if (rapor.TasarrufOnerileri.Any())
                {
                    sb.AppendLine();
                    sb.AppendLine("Kural tabanlı uyarılar:");
                    foreach (string oneri in rapor.TasarrufOnerileri) sb.AppendLine($"• {oneri}");
                }
                if (!string.IsNullOrWhiteSpace(rapor.Uyari))
                {
                    sb.AppendLine();
                    sb.Append($"⚠ {rapor.Uyari}");
                }
                BalonEkle(sb.ToString().TrimEnd(), false, $"Asistan • {rapor.Kaynak}");
            });
        }

        private async Task SoruSorAsync()
        {
            string soru = _txtSoru.Text.Trim();
            if (soru.Length == 0 || _ilerleme.Visible) return;

            await CalistirAsync("Yanıt hazırlanıyor...", async iptal =>
            {
                BalonEkle(soru, true, "Sen");
                _txtSoru.Text = string.Empty;
                var yanit = await Baglam.Analiz.SoruSorAsync(soru, Baglam.Ay, Baglam.Yil, iptal);
                BalonEkle(yanit.Yanit.Trim(), false, $"Asistan • {yanit.Kaynak}");
            });
        }

        private async Task CalistirAsync(string durum, Func<CancellationToken, Task> is_)
        {
            if (_ilerleme.Visible) return;
            string eskiDurum = _lblDurum.Text;
            Mesgul(true, durum);
            try
            {
                await is_(_iptal.Token);
            }
            catch (OperationCanceledException) when (_iptal.IsCancellationRequested)
            {
                // Uygulama kapanıyor.
            }
            catch (Exception ex)
            {
                if (!IsDisposed) BalonEkle("Bir sorun oluştu: " + ex.Message, false, "Asistan • hata");
            }
            finally
            {
                if (!IsDisposed) Mesgul(false, eskiDurum);
            }
        }

        private void Mesgul(bool mesgul, string durum)
        {
            _ilerleme.Visible = mesgul;
            _btnGonder.Enabled = _btnAnaliz.Enabled = !mesgul;
            _lblDurum.Text = durum;
            UseWaitCursor = mesgul;
            if (!mesgul) _txtSoru.Focus();
        }

        private void BalonEkle(string metin, bool kullanici, string ust)
        {
            if (IsDisposed) return;
            var balon = new SohbetBalonu(metin, kullanici, ust) { Dock = DockStyle.Top };
            balon.Height = balon.YukseklikHesapla(Math.Max(Tema.S(300), _sohbet.ClientSize.Width));
            _sohbet.Controls.Add(balon);
            _sohbet.Controls.SetChildIndex(balon, 0);
            _sohbet.ScrollControlIntoView(balon);
        }

        private void BalonlariBoyutla()
        {
            int w = _sohbet.ClientSize.Width;
            if (w <= 0) return;
            _sohbet.SuspendLayout();
            foreach (var b in _sohbet.Controls.OfType<SohbetBalonu>())
                b.Height = b.YukseklikHesapla(w);
            _sohbet.ResumeLayout();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _iptal.Cancel();
                _iptal.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
