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
    /// <summary>Banka kartı görünümlü hesaplar ve seçili hesabın tüm hareketleri.</summary>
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
        private readonly Kart _kartHareket = new("Hesap Hareketleri");
        private readonly GridControl _izgara;
        private readonly GridView _gorunum;
        private int? _seciliHesap;

        public HesaplarSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            _kartlar = Tema.ZeminUygula(new FlowLayoutPanel { Dock = DockStyle.Top, Height = Tema.S(172), WrapContents = false, AutoScroll = true });

            (_izgara, _gorunum) = WebIzgara.Olustur();
            WebIzgara.TarihKolonu(_gorunum);
            var tur = WebIzgara.Kolon(_gorunum, "Tur", "Tür", 70);
            WebIzgara.HapKolonu(_gorunum, tur, v => Equals(v, IslemTuru.Gelir) ? Tema.Gelir : Tema.Gider);
            WebIzgara.NoktaliKolon(_gorunum, WebIzgara.Kolon(_gorunum, "Kategori", "Kategori", 140));
            WebIzgara.OdemeKolonu(_gorunum, WebIzgara.Kolon(_gorunum, "OdemeYontemi", "Ödeme", 95));
            WebIzgara.Kolon(_gorunum, "Aciklama", "Açıklama", 200);
            WebIzgara.IsaretliTutar(_gorunum, WebIzgara.ParaKolonu(_gorunum, "Tutar", "Tutar", 120));
            _gorunum.Columns["Tarih"].SortOrder = DevExpress.Data.ColumnSortOrder.Descending;
            _gorunum.DoubleClick += (_, _) =>
            {
                if (_gorunum.GetFocusedRow() is IslemSatiri s) Baglam.IslemPenceresiAc(s.Id);
            };

            _kartHareket.Controls.Add(_izgara);
            Govde.Controls.Add(_kartHareket);
            Govde.Controls.Add(_kartlar);
        }

        public override string Baslik => "Hesaplar";
        public override string AltBaslik => "Cüzdanların, kartların ve birikim hesapların";

        public override void Yenile()
        {
            var hesaplar = Baglam.Finans.HesaplariGetir();
            _kartlar.SuspendLayout();
            foreach (Control c in _kartlar.Controls.Cast<Control>().ToList()) c.Dispose();
            _kartlar.Controls.Clear();

            for (int i = 0; i < hesaplar.Count; i++)
            {
                var h = hesaplar[i];
                var (r1, r2) = KartRenkleri[i % KartRenkleri.Length];
                var kart = new HesapKarti(h.Id, h.Hesap, h.Bakiye, h.AcilisBakiyesi, r1, r2);
                kart.Click += (_, _) => HesapSec(h.Id);
                _kartlar.Controls.Add(kart);
            }
            _kartlar.ResumeLayout();

            if (!_seciliHesap.HasValue || hesaplar.All(h => h.Id != _seciliHesap)) _seciliHesap = hesaplar.FirstOrDefault()?.Id;
            HesapSec(_seciliHesap);
        }

        private void HesapSec(int? id)
        {
            _seciliHesap = id;
            foreach (var k in _kartlar.Controls.OfType<HesapKarti>()) k.Secili = k.HesapId == id;
            if (id is not int hesapId)
            {
                _izgara.DataSource = null;
                return;
            }

            Baglam.Guvenli(() =>
            {
                var hareketler = Baglam.Finans.IslemleriGetir(hesapId: hesapId);
                var kart = _kartlar.Controls.OfType<HesapKarti>().First(k => k.HesapId == hesapId);
                decimal gelir = hareketler.Where(x => x.Tur == IslemTuru.Gelir).Sum(x => x.Tutar);
                decimal gider = hareketler.Where(x => x.Tur == IslemTuru.Gider).Sum(x => x.Tutar);
                _kartHareket.Baslik = $"{kart.Ad} — tüm hareketler";
                _kartHareket.SagBilgi = $"{hareketler.Count} işlem  •  Giriş {gelir:N0} ₺  •  Çıkış {gider:N0} ₺";
                _kartHareket.Invalidate();
                _izgara.DataSource = hareketler;
            });
        }
    }
}
