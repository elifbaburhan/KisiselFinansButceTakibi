using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KisiselFinansApp.Models;
using KisiselFinansApp.Models.Raporlar;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Ana sayfa: üstte harcama girişi, altında kartlarda kalan ve seçili kartın harcamaları.</summary>
    public sealed class HesaplarSayfasi : SayfaTemeli
    {
        private static readonly (Color, Color)[] KartRenkleri =
        {
            (Tema.Renk("#4F46E5"), Tema.Renk("#9333EA")),
            (Tema.Renk("#0EA5E9"), Tema.Renk("#2563EB")),
            (Tema.Renk("#F43F5E"), Tema.Renk("#F97316")),
            (Tema.Renk("#059669"), Tema.Renk("#14B8A6")),
            (Tema.Renk("#DB2777"), Tema.Renk("#A855F7")),
            (Tema.Renk("#D97706"), Tema.Renk("#EAB308")),
        };

        private readonly FlowLayoutPanel _kartlar;
        private readonly HizliIslemKarti _hizli;
        private readonly HalkaGrafik _halka = new() { OrtaBaslik = "Harcanan" };
        private readonly Kart _kartDagilim = new("Nereye Harcandı");
        private readonly Kart _kartHareket = new("Hesap Hareketleri");
        private readonly GridControl _izgara;
        private CuzdanOzeti _ozet = new();
        private int? _seciliHesap;

        public HesaplarSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            _hizli = new HizliIslemKarti(baglam);
            _hizli.HesapSecildi += (_, id) => HesapSec(id);
            _kartlar = Tema.ZeminUygula(new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false, AutoScroll = true });

            GridView gorunum;
            (_izgara, gorunum) = WebIzgara.Olustur();
            // Satırlar işlem sırasıyla gelir; "kalan" sütunu ancak bu sırada anlamlıdır.
            gorunum.OptionsCustomization.AllowSort = false;
            WebIzgara.TarihKolonu(gorunum).Width = 125;
            WebIzgara.NoktaliKolon(gorunum, WebIzgara.Kolon(gorunum, nameof(HareketSatiri.Kategori), "Nereye", 140));
            WebIzgara.Kolon(gorunum, nameof(HareketSatiri.Aciklama), "Açıklama", 200);
            WebIzgara.IsaretliTutar(gorunum, WebIzgara.ParaKolonu(gorunum, nameof(HareketSatiri.Tutar), "Tutar", 120));
            WebIzgara.ParaKolonu(gorunum, nameof(HareketSatiri.Kalan), "Kalan", 120);
            gorunum.DoubleClick += (_, _) =>
            {
                if (gorunum.GetFocusedRow() is HareketSatiri s) Baglam.IslemPenceresiAc(s.Id);
            };

            _kartDagilim.Controls.Add(_halka);
            _kartHareket.Controls.Add(_izgara);

            var alt = Izgara(2, 1);
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            alt.Controls.Add(_kartHareket, 0, 0);
            alt.Controls.Add(_kartDagilim, 1, 0);

            // Ekleme kutusu kaydırılan şeridin dışında durur; kart sayısı artsa da hep görünür.
            var ekle = new IslemKutusu("Kart ekle", "Banka, kart ve bakiye gir",
                Tema.Vurgu1, Tema.Vurgu2, SvgIkonlar.BeyazArti) { Width = Tema.S(160), Margin = new Padding(Tema.S(8)) };
            ekle.Click += (_, _) => PencereAc(null);
            var ust = Izgara(2, 1);
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Tema.S(176)));
            ust.Controls.Add(_kartlar, 0, 0);
            ust.Controls.Add(ekle, 1, 0);

            var kok = Izgara(1, 3);
            kok.MinimumSize = new Size(Tema.S(900), Tema.S(680));
            kok.RowStyles.Add(new RowStyle(SizeType.Absolute, HizliIslemKarti.ToplamYukseklik));
            kok.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(212)));
            kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            kok.Controls.Add(_hizli, 0, 0);
            kok.Controls.Add(ust, 0, 1);
            kok.Controls.Add(alt, 0, 2);
            Govde.Controls.Add(kok);
        }

        public override string Baslik => "Ana Sayfa";
        public override string AltBaslik => $"{Baglam.DonemAdi} — harcamanı yaz, kartlarında ne kaldığını gör";

        public override bool HizliGirisVar => true;

        public override void Yenile()
        {
            _ozet = Baglam.Rapor.CuzdanOzetiHazirla(Baglam.Ay, Baglam.Yil);
            _kartlar.SuspendLayout();
            foreach (Control c in _kartlar.Controls.Cast<Control>().ToList()) c.Dispose();
            _kartlar.Controls.Clear();

            for (int i = 0; i < _ozet.Kartlar.Count; i++)
            {
                var durum = _ozet.Kartlar[i];
                int id = durum.Hesap.Id;
                var (r1, r2) = KartRenkleri[i % KartRenkleri.Length];
                var kart = new HesapKarti(durum, r1, r2);
                kart.Click += (_, _) => HesapSec(id);
                kart.DuzenleTiklandi += (_, _) => PencereAc(id);
                _kartlar.Controls.Add(kart);
            }
            _kartlar.ResumeLayout();

            _hizli.Doldur();
            if (_ozet.Kartlar.All(k => k.Hesap.Id != _seciliHesap))
                _seciliHesap = _ozet.Kartlar.OrderByDescending(k => k.Gider).FirstOrDefault()?.Hesap.Id;
            HesapSec(_seciliHesap);
        }

        private void PencereAc(int? hesapId)
        {
            // Kart, kendi tıklama olayı içinde yok edilmesin diye pencere olay bittikten sonra açılır.
            BeginInvoke(() =>
            {
                using var dlg = new HesapDialogu(Baglam, hesapId);
                if (dlg.ShowDialog(Baglam.AnaForm) == DialogResult.OK) Baglam.VeriDegistiBildir();
            });
        }

        private void HesapSec(int? id)
        {
            _seciliHesap = id;
            foreach (var k in _kartlar.Controls.OfType<HesapKarti>()) k.Secili = k.HesapId == id;
            if (id is int secili) _hizli.HesapSec(secili);

            var durum = _ozet.Kartlar.FirstOrDefault(k => k.Hesap.Id == id);
            if (durum == null)
            {
                _izgara.DataSource = null;
                _halka.Dilimler = System.Array.Empty<GrafikDilimi>();
                return;
            }

            _halka.BosMetin = $"{durum.Hesap.TamAd} ile bu dönemde harcama yok";
            _halka.Dilimler = durum.Harcamalar
                .Select(h => new GrafikDilimi(h.Kategori, h.Tutar, Tema.AdaGoreRenk(h.Kategori))).ToList();
            _kartDagilim.SagBilgi = durum.Hesap.TamAd;
            _kartDagilim.Invalidate();

            Baglam.Guvenli(() =>
            {
                var hareketler = Baglam.Rapor.HesapHareketleriGetir(durum.Hesap.Id, Baglam.DonemSonu);
                _kartHareket.Baslik = $"{durum.Hesap.TamAd} — hareketler";
                _kartHareket.SagBilgi = $"{hareketler.Count} işlem  •  Düzenlemek için çift tıkla";
                _kartHareket.Invalidate();
                _izgara.DataSource = hareketler;
            });
        }
    }
}
