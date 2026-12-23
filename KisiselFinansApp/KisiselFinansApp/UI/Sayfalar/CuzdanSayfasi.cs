using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Cüzdanım: tüm hesapların toplamında ne vardı, nereye harcandı, ne kaldı.</summary>
    public sealed class CuzdanSayfasi : SayfaTemeli
    {
        private readonly GradyanKart _kToplam = new("Toplam Param", Tema.Renk("#4F46E5"), Tema.Renk("#818CF8"), SvgIkonlar.BeyazPara);
        private readonly GradyanKart _kHarcanan = new("Harcadığım", Tema.Renk("#E11D48"), Tema.Renk("#FB7185"), SvgIkonlar.BeyazAsagi);
        private readonly GradyanKart _kKalan = new("Kalan Param", Tema.Renk("#059669"), Tema.Renk("#34D399"), SvgIkonlar.BeyazCuzdan);
        private readonly SeyirGrafigi _seyir = new();
        private readonly IlerlemeListesi _nereye = new() { Dock = DockStyle.Top, BosMetin = "Bu dönemde harcama yok" };
        private readonly KartHarcamaGrafigi _kartlar = new();
        private readonly Kart _kartNereye = new("Nereye Harcadım");
        private readonly Kart _kartKartlar = new("Hangi Karttan Ne Harcadım, Ne Kaldı") { SagBilgi = "Gri: kalan" };
        private readonly Kart _kartSeyir = new("Param Gün Gün Nasıl Değişti");

        public CuzdanSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            var kpi = Izgara(3, 1);
            var ozetler = new[] { _kToplam, _kHarcanan, _kKalan };
            for (int i = 0; i < ozetler.Length; i++)
            {
                kpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / ozetler.Length));
                kpi.Controls.Add(ozetler[i], i, 0);
            }

            _kartNereye.Controls.Add(Kaydirilir(_nereye));
            _kartKartlar.Controls.Add(Kaydirilir(_kartlar));
            _kartSeyir.Controls.Add(_seyir);

            var kok = Izgara(1, 3);
            kok.MinimumSize = new Size(Tema.S(900), Tema.S(680));
            kok.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(140)));
            kok.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
            kok.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
            kok.Controls.Add(kpi, 0, 0);
            kok.Controls.Add(Ikili(_kartNereye, _kartKartlar, 50), 0, 1);
            kok.Controls.Add(_kartSeyir, 0, 2);
            Govde.Controls.Add(kok);
        }

        private static Panel Kaydirilir(Control icerik)
        {
            var p = Tema.ZeminUygula(new Panel { Dock = DockStyle.Fill, AutoScroll = true }, kart: true);
            p.Controls.Add(icerik);
            return p;
        }

        private static TableLayoutPanel Ikili(Control sol, Control sag, int solYuzde)
        {
            var t = Izgara(2, 1);
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, solYuzde));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 - solYuzde));
            t.Controls.Add(sol, 0, 0);
            t.Controls.Add(sag, 1, 0);
            return t;
        }

        public override string Baslik => "Cüzdanım";
        public override string AltBaslik => $"{Baglam.DonemAdi} — toplam paran, harcadıkların ve kalan";

        public override void Yenile()
        {
            var o = Baglam.Rapor.CuzdanOzetiHazirla(Baglam.Ay, Baglam.Yil);

            _kToplam.Deger = $"{o.ToplamPara:N2} ₺";
            _kToplam.AltYazi = $"Ay başı {o.DonemBasi:N0} ₺ + gelir {o.Gelir:N0} ₺";
            _kHarcanan.Deger = $"{o.Harcanan:N2} ₺";
            _kHarcanan.AltYazi = o.Harcamalar.Count == 0 ? "Henüz harcama yok" : $"En çok: {o.Harcamalar[0].Kategori}";
            _kKalan.Deger = $"{o.Kalan:N2} ₺";
            decimal borc = -o.Kartlar.Where(k => k.Bakiye < 0).Sum(k => k.Bakiye);
            _kKalan.AltYazi = $"Kalan oran: %{o.KalanOrani:0.#}" + (borc > 0 ? $"  •  {borc:N0} ₺ borç düşüldü" : string.Empty);

            _seyir.Veri = o.GunlukSeyir;
            _kartlar.Kartlar = o.Kartlar;
            _nereye.Satirlar = o.Harcamalar
                .Select(h => new IlerlemeSatiri(h.Kategori, h.Tutar, o.Harcanan, $"{h.Tutar:N2} ₺  •  %{h.Pay:0.#}", Tema.AdaGoreRenk(h.Kategori)))
                .ToList();
            _nereye.Height = Tema.S(Math.Max(1, o.Harcamalar.Count) * _nereye.SatirYuksekligi);
            _kartNereye.SagBilgi = $"Toplam {o.Harcanan:N2} ₺";
            _kartNereye.Invalidate();
        }
    }
}
