using System;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KisiselFinansApp.Models;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Pano: özet kartları, harcama dağılımı, 6 aylık trend, bütçe limitleri ve son işlemler.</summary>
    public sealed class GenelBakisSayfasi : SayfaTemeli
    {
        private readonly KarsilamaBandi _bant = new();
        private readonly GradyanKart _kGelir = new("Toplam Gelir", Tema.Renk("#059669"), Tema.Renk("#34D399"), SvgIkonlar.BeyazYukari);
        private readonly GradyanKart _kGider = new("Toplam Gider", Tema.Renk("#E11D48"), Tema.Renk("#FB7185"), SvgIkonlar.BeyazAsagi);
        private readonly GradyanKart _kNet = new("Net Bakiye", Tema.Renk("#4F46E5"), Tema.Renk("#818CF8"), SvgIkonlar.BeyazCuzdan);
        private readonly GradyanKart _kOran = new("Tasarruf Oranı", Tema.Renk("#D97706"), Tema.Renk("#FBBF24"), SvgIkonlar.BeyazYuzde);
        private readonly GradyanKart _kTaksit = new("Gelecek Taksitler", Tema.Renk("#0891B2"), Tema.Renk("#22D3EE"), SvgIkonlar.BeyazTakvim);

        private readonly HalkaGrafik _halka = new();
        private readonly CubukGrafik _cubuk = new();
        private readonly IlerlemeListesi _limitler = new() { BosMetin = "Henüz bütçe limiti tanımlanmadı" };
        private readonly Kart _kartDagilim = new("Harcama Dağılımı");
        private readonly Kart _kartTrend = new("Son 6 Ay: Gelir & Gider");
        private readonly Kart _kartLimit = new("Bütçe Limitleri");
        private readonly Kart _kartSon = new("Son İşlemler");
        private readonly GridControl _izgara;
        private readonly GridView _gorunum;

        public GenelBakisSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            (_izgara, _gorunum) = WebIzgara.Olustur();
            WebIzgara.TarihKolonu(_gorunum).Width = 80;
            var kat = WebIzgara.Kolon(_gorunum, "Kategori", "Kategori", 130);
            WebIzgara.NoktaliKolon(_gorunum, kat);
            WebIzgara.Kolon(_gorunum, "Aciklama", "Açıklama", 140);
            var tutar = WebIzgara.ParaKolonu(_gorunum, "Tutar", "Tutar", 100);
            WebIzgara.IsaretliTutar(_gorunum, tutar);
            _gorunum.DoubleClick += (_, _) =>
            {
                if (_gorunum.GetFocusedRow() is Models.Raporlar.IslemSatiri s) Baglam.IslemPenceresiAc(s.Id);
            };

            _bant.AksiyonTiklandi += (_, _) => Baglam.SayfayaGit?.Invoke("asistan");

            var kpi = Izgara(5, 1);
            for (int i = 0; i < 5; i++) kpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            kpi.Controls.AddRange(new Control[] { _kGelir, _kGider, _kNet, _kOran, _kTaksit });
            for (int i = 0; i < kpi.Controls.Count; i++) kpi.SetColumn(kpi.Controls[i], i);

            _kartDagilim.Controls.Add(_halka);
            _kartTrend.Controls.Add(_cubuk);
            _kartLimit.Controls.Add(_limitler);
            _kartSon.Controls.Add(_izgara);

            var orta = Izgara(2, 1);
            orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            orta.Controls.Add(_kartDagilim, 0, 0);
            orta.Controls.Add(_kartTrend, 1, 0);

            var alt = Izgara(2, 1);
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            alt.Controls.Add(_kartLimit, 0, 0);
            alt.Controls.Add(_kartSon, 1, 0);

            var kok = Izgara(1, 4);
            kok.MinimumSize = new System.Drawing.Size(Tema.S(900), Tema.S(880));
            kok.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(126)));
            kok.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(140)));
            kok.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            kok.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            kok.Controls.Add(_bant, 0, 0);
            kok.Controls.Add(kpi, 0, 1);
            kok.Controls.Add(orta, 0, 2);
            kok.Controls.Add(alt, 0, 3);
            Govde.Controls.Add(kok);
        }

        public override string Baslik => "Genel Bakış";
        public override string AltBaslik => $"{Baglam.DonemAdi} dönemi finansal özetin";

        public override void Yenile()
        {
            var ozet = Baglam.Rapor.AylikOzetHazirla(Baglam.Ay, Baglam.Yil);

            string durum = ozet.NetBakiye >= 0
                ? $"Bu ay gelirin giderini {ozet.NetBakiye:N0} ₺ aşıyor — tasarruf oranın %{ozet.TasarrufOrani:0.#}."
                : $"Dikkat: bu ay giderlerin gelirini {Math.Abs(ozet.NetBakiye):N0} ₺ aştı.";
            int asilan = ozet.ButceDurumu.Count(b => b.KullanimYuzdesi >= 100);
            if (asilan > 0) durum += $"  {asilan} kategoride limit aşıldı.";
            _bant.Ayarla($"Merhaba! {Baglam.DonemAdi} özetin hazır", durum);

            _kGelir.Deger = $"{ozet.ToplamGelir:N2} ₺";
            _kGelir.AltYazi = $"{ozet.IslemSayisi} işlem bu dönemde";
            _kGider.Deger = $"{ozet.ToplamGider:N2} ₺";
            var enCok = ozet.KategoriDagilimi.FirstOrDefault();
            _kGider.AltYazi = enCok == null ? "Henüz gider yok" : $"En çok: {enCok.Kategori}";
            _kNet.Deger = $"{ozet.NetBakiye:N2} ₺";
            _kNet.AltYazi = ozet.NetBakiye >= 0 ? "Gelir giderden fazla" : "Eksidesin";
            _kOran.Deger = $"%{ozet.TasarrufOrani:0.0}";
            _kOran.AltYazi = ozet.TasarrufOrani >= 20 ? "Hedef (%20) tuttu" : "Hedef: %20 ve üzeri";
            _kTaksit.Deger = $"{ozet.GelecekTaksitYuku:N2} ₺";
            _kTaksit.AltYazi = "Önümüzdeki 3 ay";

            _halka.Dilimler = ozet.KategoriDagilimi
                .Select(k => new GrafikDilimi(k.Kategori, k.Tutar, Tema.AdaGoreRenk(k.Kategori)))
                .ToList();
            _kartDagilim.SagBilgi = Baglam.DonemAdi;
            _kartDagilim.Invalidate();

            _cubuk.Veri = ozet.AylikTrend.Select(t => new CubukVerisi(AyKisaAdi(t.Donem), t.Gelir, t.Gider)).ToList();

            _limitler.Satirlar = ozet.ButceDurumu
                .Select(b => new IlerlemeSatiri(b.Kategori, b.Harcanan, b.Limit, $"{b.Harcanan:N0} / {b.Limit:N0} ₺  •  %{b.KullanimYuzdesi:0}"))
                .ToList();

            var son = Baglam.Finans.IslemleriGetir(Baglam.DonemBasi, Baglam.DonemSonu)
                .OrderByDescending(i => i.Tarih).ThenByDescending(i => i.Id).Take(8).ToList();
            _izgara.DataSource = son;
            _kartSon.SagBilgi = "Düzenlemek için çift tıkla";
            _kartSon.Invalidate();
        }

        private static string AyKisaAdi(string donem)
        {
            // "MM/yyyy" → "Ara"
            if (DateTime.TryParseExact(donem, "MM/yyyy", WebIzgara.Tr, System.Globalization.DateTimeStyles.None, out var t))
                return WebIzgara.Tr.TextInfo.ToTitleCase(t.ToString("MMM", WebIzgara.Tr));
            return donem;
        }
    }
}
