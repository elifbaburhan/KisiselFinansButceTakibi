using System;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using KisiselFinansApp.Services.YapayZeka;

namespace KisiselFinansApp.UI
{
    /// <summary>Yapay zeka bütçe analizi ve soru-cevap asistanı penceresi.</summary>
    public sealed class YapayZekaFormu : XtraForm
    {
        private readonly IButceAnalizServisi _analiz;
        private readonly int _ay;
        private readonly int _yil;
        private readonly CancellationTokenSource _iptal = new();

        private readonly MemoEdit _memoSohbet = new();
        private readonly TextEdit _txtSoru = new();
        private readonly SimpleButton _btnSor = new();
        private readonly SimpleButton _btnAnaliz = new();
        private readonly MarqueeProgressBarControl _ilerleme = new();
        private readonly LabelControl _lblKaynak = new();

        private static readonly string[] OrnekSorular =
        {
            "Bu ay en çok nereye harcadım?",
            "Hangi limit risk altında?",
            "Nasıl tasarruf edebilirim?"
        };

        public YapayZekaFormu(IButceAnalizServisi analiz, int ay, int yil, string donemAdi)
        {
            _analiz = analiz ?? throw new ArgumentNullException(nameof(analiz));
            _ay = ay;
            _yil = yil;

            Text = $"Yapay Zeka Asistanı — {donemAdi}";
            Size = new Size(820, 640);
            MinimumSize = new Size(620, 480);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;

            ArayuzuKur();
            FormClosing += (_, _) => _iptal.Cancel();
        }

        private void ArayuzuKur()
        {
            var pnlUst = new PanelControl { Dock = DockStyle.Top, Height = 44, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 10, 12, 4) };
            _btnAnaliz.Text = "Bütçe Analizi Yap";
            _btnAnaliz.Dock = DockStyle.Left;
            _btnAnaliz.Width = 150;
            _btnAnaliz.ImageOptions.SvgImage = SvgIkonlar.YapayZeka;
            _btnAnaliz.ImageOptions.SvgImageSize = new Size(16, 16);
            _btnAnaliz.Click += async (_, _) => await AnalizYapAsync();

            _lblKaynak.Dock = DockStyle.Fill;
            _lblKaynak.AutoSizeMode = LabelAutoSizeMode.None;
            _lblKaynak.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
            _lblKaynak.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            _lblKaynak.Appearance.ForeColor = DevExpress.LookAndFeel.DXSkinColors.ForeColors.DisabledText;
            _lblKaynak.Text = "Yanıtlar yalnızca bu uygulamadaki verilere dayanır.";
            pnlUst.Controls.Add(_lblKaynak);
            pnlUst.Controls.Add(_btnAnaliz);

            _memoSohbet.Dock = DockStyle.Fill;
            _memoSohbet.Properties.ReadOnly = true;
            _memoSohbet.Properties.ScrollBars = ScrollBars.Vertical;
            _memoSohbet.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);
            _memoSohbet.Properties.Appearance.Options.UseFont = true;

            var pnlOrta = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 4) };
            pnlOrta.Controls.Add(_memoSohbet);

            _ilerleme.Dock = DockStyle.Top;
            _ilerleme.Height = 6;
            _ilerleme.Visible = false;

            var pnlOrnek = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(8, 4, 8, 0), BackColor = Color.Transparent };
            foreach (string ornek in OrnekSorular)
            {
                var b = new SimpleButton { Text = ornek, AutoSize = true, Margin = new Padding(4, 0, 4, 0) };
                b.Click += async (_, _) => { _txtSoru.Text = ornek; await SoruSorAsync(); };
                pnlOrnek.Controls.Add(b);
            }

            var pnlSoru = new PanelControl { Dock = DockStyle.Top, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 6, 12, 8) };
            _txtSoru.Dock = DockStyle.Fill;
            _txtSoru.Properties.NullValuePrompt = "Bütçeniz hakkında bir soru yazın ve Enter'a basın...";
            _txtSoru.Properties.MaxLength = 500;
            _txtSoru.KeyDown += async (_, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                await SoruSorAsync();
            };
            _btnSor.Text = "Sor";
            _btnSor.Dock = DockStyle.Right;
            _btnSor.Width = 90;
            _btnSor.Click += async (_, _) => await SoruSorAsync();
            pnlSoru.Controls.Add(_txtSoru);
            pnlSoru.Controls.Add(_btnSor);

            var pnlAlt = new PanelControl { Dock = DockStyle.Bottom, Height = 90, BorderStyle = BorderStyles.NoBorder };
            pnlAlt.Controls.Add(pnlSoru);
            pnlAlt.Controls.Add(pnlOrnek);
            pnlAlt.Controls.Add(_ilerleme);

            Controls.Add(pnlOrta);
            Controls.Add(pnlAlt);
            Controls.Add(pnlUst);
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _txtSoru.Focus();
            await AnalizYapAsync();
        }

        private async Task AnalizYapAsync()
        {
            await CalistirAsync("Bütçe analizi hazırlanıyor...", async iptal =>
            {
                var rapor = await _analiz.AylikAnalizVeOneriUretAsync(_ay, _yil, iptal);

                var sb = new StringBuilder();
                sb.AppendLine("■ BÜTÇE ANALİZİ");
                sb.AppendLine(rapor.Ozet);
                sb.AppendLine();
                if (!string.IsNullOrWhiteSpace(rapor.YapayZekaYorumu))
                {
                    sb.AppendLine($"Yapay zeka yorumu ({rapor.Kaynak}):");
                    sb.AppendLine(rapor.YapayZekaYorumu);
                    sb.AppendLine();
                }
                sb.AppendLine("Kural tabanlı uyarılar:");
                foreach (string oneri in rapor.TasarrufOnerileri)
                    sb.AppendLine($"• {oneri}");
                if (!string.IsNullOrWhiteSpace(rapor.Uyari))
                {
                    sb.AppendLine();
                    sb.AppendLine($"⚠ {rapor.Uyari}");
                }

                Yaz(sb.ToString());
                _lblKaynak.Text = $"Kaynak: {rapor.Kaynak}";
            });
        }

        private async Task SoruSorAsync()
        {
            string soru = _txtSoru.Text.Trim();
            if (soru.Length == 0) return;

            await CalistirAsync("Yanıt hazırlanıyor...", async iptal =>
            {
                Yaz($"▶ Siz: {soru}");
                _txtSoru.Text = string.Empty;
                var yanit = await _analiz.SoruSorAsync(soru, _ay, _yil, iptal);
                Yaz($"◆ Asistan ({yanit.Kaynak}):{Environment.NewLine}{yanit.Yanit}");
                _lblKaynak.Text = $"Kaynak: {yanit.Kaynak}";
            });
        }

        private async Task CalistirAsync(string durumMetni, Func<CancellationToken, Task> is_)
        {
            MesgulModu(true, durumMetni);
            try
            {
                await is_(_iptal.Token);
            }
            catch (OperationCanceledException) when (_iptal.IsCancellationRequested)
            {
                // Pencere kapatıldı; sessizce çık.
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    XtraMessageBox.Show(this, ex.Message, "Yapay Zeka", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                if (!IsDisposed) MesgulModu(false, null);
            }
        }

        private void MesgulModu(bool mesgul, string? metin)
        {
            _ilerleme.Visible = mesgul;
            _btnSor.Enabled = _btnAnaliz.Enabled = _txtSoru.Enabled = !mesgul;
            if (metin != null) _lblKaynak.Text = metin;
            UseWaitCursor = mesgul;
            if (!mesgul) _txtSoru.Focus();
        }

        private void Yaz(string metin)
        {
            if (IsDisposed) return;
            string mevcut = _memoSohbet.Text;
            _memoSohbet.Text = (mevcut.Length == 0 ? string.Empty : mevcut + Environment.NewLine + Environment.NewLine)
                               + metin.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
            _memoSohbet.SelectionStart = _memoSohbet.Text.Length;
            _memoSohbet.ScrollToCaret();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _iptal.Dispose();
            base.Dispose(disposing);
        }
    }
}
