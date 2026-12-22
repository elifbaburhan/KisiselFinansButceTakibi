using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Birikim hedefleri (kumbaralar): ilerleme çubukları ve para ekleme formu.</summary>
    public sealed class KumbaralarSayfasi : SayfaTemeli
    {
        private readonly IlerlemeListesi _liste = new() { BosMetin = "Henüz kumbara yok. Sağdan ilk hedefini oluştur!", SatirYuksekligi = 64 };
        private readonly Kart _kartListe = new("Birikim Hedeflerim");
        private readonly ComboBoxEdit _cmbAd = new();
        private readonly SpinEdit _spnHedef = new();
        private readonly SpinEdit _spnEkle = new();

        public KumbaralarSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            _kartListe.Controls.Add(_liste);

            _cmbAd.Properties.NullValuePrompt = "Yeni ad yaz veya listeden seç";
            _cmbAd.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard;
            _cmbAd.SelectedIndexChanged += (_, _) => _spnHedef.Value = 0;
            foreach (var s in new[] { _spnHedef, _spnEkle })
            {
                s.Properties.MinValue = -100_000_000;
                s.Properties.MaxValue = 100_000_000;
                s.Properties.EditMask = "n2";
                s.Properties.Increment = 100;
                EditorYazisi(s);
            }
            _spnHedef.Properties.MinValue = 0;
            EditorYazisi(_cmbAd);

            var btn = new RenkliButon("Kaydet", Tema.Renk("#D97706"), Tema.Renk("#F472B6"), SvgIkonlar.BeyazPara) { KartUzerinde = true, Margin = new Padding(0, Tema.S(10), 0, 0) };
            btn.Click += (_, _) => Kaydet();

            var form = FormAkisi();
            AlanEkle(form, "Kumbara adı", _cmbAd);
            AlanEkle(form, "Hedef tutar (₺) — mevcut kumbarada 0 bırakırsan değişmez", _spnHedef);
            AlanEkle(form, "Eklenecek para (₺) — çekmek için eksi gir", _spnEkle);
            form.Controls.Add(btn);
            var kartForm = new Kart("Kumbara Oluştur / Para Ekle");
            kartForm.Controls.Add(form);

            var kok = Izgara(2, 1);
            kok.MinimumSize = new System.Drawing.Size(Tema.S(800), Tema.S(480));
            kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            kok.Controls.Add(_kartListe, 0, 0);
            kok.Controls.Add(kartForm, 1, 0);
            Govde.Controls.Add(kok);
        }

        public override string Baslik => "Kumbaralar";
        public override string AltBaslik => "Hedeflerine adım adım yaklaş";

        public override void Yenile()
        {
            var kumbaralar = Baglam.Finans.KumbaralariGetir();
            _liste.Satirlar = kumbaralar
                .Select((k, i) => new IlerlemeSatiri(k.Ad, k.MevcutTutar, k.HedefTutar,
                    $"{k.MevcutTutar:N0} / {k.HedefTutar:N0} ₺  •  %{k.TamamlanmaOrani:0}  •  Kalan {k.KalanTutar:N0} ₺",
                    Tema.Palet[(i * 3 + 1) % Tema.Palet.Length]))
                .ToList();
            decimal toplam = kumbaralar.Sum(k => k.MevcutTutar);
            _kartListe.SagBilgi = $"Toplam birikim: {toplam:N2} ₺";
            _kartListe.Invalidate();

            _cmbAd.Properties.Items.Clear();
            _cmbAd.Properties.Items.AddRange(kumbaralar.Select(k => k.Ad).ToArray());
        }

        private void Kaydet()
        {
            string ad = _cmbAd.Text.Trim();
            if (ad.Length == 0)
            {
                XtraMessageBox.Show(Baglam.AnaForm, "Kumbara için bir ad girin.", "Kumbara", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            decimal hedef = _spnHedef.Value, ekle = _spnEkle.Value;
            if (!Baglam.Guvenli(() => Baglam.Finans.KumbaraEkleVeyaParaEkle(ad, hedef, ekle))) return;
            _spnEkle.Value = 0;
            Baglam.VeriDegistiBildir();
            Baglam.Bildir("Kumbara güncellendi", ekle == 0 ? $"\"{ad}\" kaydedildi." : $"\"{ad}\" kumbarasına {ekle:N2} ₺ eklendi.");
        }
    }
}
