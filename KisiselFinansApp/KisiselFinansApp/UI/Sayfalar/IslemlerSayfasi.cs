using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KisiselFinansApp.Models;
using KisiselFinansApp.Models.Raporlar;
using KisiselFinansApp.UI.Bilesenler;

namespace KisiselFinansApp.UI.Sayfalar
{
    /// <summary>Dönem işlemleri tablosu: arama, gelir/gider filtresi, düzenleme, silme, Excel ve yazdırma.</summary>
    public sealed class IslemlerSayfasi : SayfaTemeli
    {
        private readonly GridControl _izgara;
        private readonly GridView _gorunum;
        private readonly TextEdit _txtAra = new();
        private readonly SekmeSecici _filtre = new(new[] { "Tümü", "Gelir", "Gider" }, new[] { Tema.Bilgi, Tema.Gelir, Tema.Gider });
        private readonly LabelControl _lblOzet;
        private readonly Kart _kart = new("İşlem Geçmişi");
        private List<IslemSatiri> _liste = new();

        public IslemlerSayfasi(UygulamaBaglami baglam) : base(baglam)
        {
            (_izgara, _gorunum) = WebIzgara.Olustur();
            WebIzgara.TarihKolonu(_gorunum);
            var tur = WebIzgara.Kolon(_gorunum, "Tur", "Tür", 70);
            WebIzgara.HapKolonu(_gorunum, tur, v => Equals(v, IslemTuru.Gelir) ? Tema.Gelir : Tema.Gider);
            var kat = WebIzgara.Kolon(_gorunum, "Kategori", "Kategori", 140);
            WebIzgara.NoktaliKolon(_gorunum, kat);
            WebIzgara.Kolon(_gorunum, "Hesap", "Hesap", 110);
            var odeme = WebIzgara.Kolon(_gorunum, "OdemeYontemi", "Ödeme", 95);
            WebIzgara.OdemeKolonu(_gorunum, odeme);
            WebIzgara.Kolon(_gorunum, "Aciklama", "Açıklama", 190);
            var taksit = WebIzgara.Kolon(_gorunum, "TaksitSayisi", "Taksit", 60);
            _gorunum.CustomColumnDisplayText += (_, e) =>
            {
                if (e.Column == taksit) e.DisplayText = e.Value is int n && n > 1 ? $"{n} ay" : "Tek";
            };
            var tutar = WebIzgara.ParaKolonu(_gorunum, "Tutar", "Tutar", 120);
            WebIzgara.IsaretliTutar(_gorunum, tutar);
            _gorunum.Columns["Tarih"].SortOrder = DevExpress.Data.ColumnSortOrder.Descending;

            _gorunum.DoubleClick += (_, _) => SeciliyiDuzenle();
            _gorunum.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Delete) SeciliyiSil();
                else if (e.KeyCode == Keys.Enter) SeciliyiDuzenle();
            };
            _gorunum.PopupMenuShowing += (_, e) =>
            {
                if (e.HitInfo.InRow) MenuGoster(e.Point);
            };

            // Araç çubuğu
            _txtAra.Properties.NullValuePrompt = "Kategori, hesap veya açıklamada ara...";
            _txtAra.Properties.NullValuePromptShowForEmptyValue = true;
            _txtAra.Width = Tema.S(300);
            _txtAra.Margin = new Padding(0, Tema.S(4), Tema.S(12), 0);
            EditorYazisi(_txtAra);
            _txtAra.EditValueChanged += (_, _) => _gorunum.ApplyFindFilter(_txtAra.Text);

            _filtre.Margin = new Padding(0, Tema.S(2), Tema.S(12), 0);
            _filtre.SecimDegisti += (_, _) =>
            {
                _gorunum.ActiveFilterString = _filtre.SeciliIndeks == 0 ? string.Empty : $"[Tur] = '{_filtre.SeciliMetin}'";
                OzetiGuncelle();
            };

            var btnExcel = new RenkliButon("Excel", Tema.Renk("#059669"), Tema.Renk("#10B981"), SvgIkonlar.BeyazTablo) { Margin = new Padding(0, Tema.S(2), Tema.S(8), 0) };
            btnExcel.Click += (_, _) => ExcelAktar();
            var btnYazdir = new RenkliButon("Yazdır", Tema.Renk("#0284C7"), Tema.Renk("#38BDF8"), SvgIkonlar.BeyazIndir) { Margin = new Padding(0, Tema.S(2), Tema.S(8), 0) };
            btnYazdir.Click += (_, _) => _izgara.ShowPrintPreview();
            var btnSabit = new RenkliButon("Sabitleri Aktar", Tema.Renk("#7C3AED"), Tema.Renk("#A78BFA"), SvgIkonlar.BeyazTekrar) { Margin = new Padding(0, Tema.S(2), Tema.S(8), 0) };
            btnSabit.Click += (_, _) => SabitleriAktar();

            var arac = Tema.ZeminUygula(new FlowLayoutPanel { Dock = DockStyle.Top, Height = Tema.S(52), WrapContents = false, Padding = new Padding(Tema.S(8), Tema.S(4), 0, 0) });
            arac.Controls.AddRange(new Control[] { _txtAra, _filtre, btnExcel, btnYazdir, btnSabit });

            _lblOzet = Etiket(string.Empty, 9.5f);
            _lblOzet.Padding = new Padding(Tema.S(10), 0, 0, Tema.S(6));

            _kart.Controls.Add(_izgara);
            _kart.SagBilgi = "Çift tık: düzenle  •  Del: sil";
            Govde.Controls.Add(_kart);
            Govde.Controls.Add(_lblOzet);
            Govde.Controls.Add(arac);
        }

        public override string Baslik => "İşlemler";
        public override string AltBaslik => $"{Baglam.DonemAdi} dönemindeki tüm gelir ve giderler";

        public override void Yenile()
        {
            int? odak = (_gorunum.GetFocusedRow() as IslemSatiri)?.Id;
            _liste = Baglam.Finans.IslemleriGetir(Baglam.DonemBasi, Baglam.DonemSonu);
            _izgara.DataSource = _liste;
            _kart.Baslik = $"İşlem Geçmişi — {Baglam.DonemAdi}";
            if (odak.HasValue)
            {
                int h = _gorunum.LocateByValue(nameof(IslemSatiri.Id), odak.Value);
                if (h >= 0) _gorunum.FocusedRowHandle = h;
            }
            OzetiGuncelle();
        }

        private void OzetiGuncelle()
        {
            var gorunen = Enumerable.Range(0, _gorunum.DataRowCount)
                .Select(i => _gorunum.GetRow(i)).OfType<IslemSatiri>().ToList();
            decimal gelir = gorunen.Where(i => i.Tur == IslemTuru.Gelir).Sum(i => i.Tutar);
            decimal gider = gorunen.Where(i => i.Tur == IslemTuru.Gider).Sum(i => i.Tutar);
            _lblOzet.Text = $"{gorunen.Count} işlem   •   Gelir: {gelir:N2} ₺   •   Gider: {gider:N2} ₺   •   Fark: {gelir - gider:N2} ₺";
        }

        private void SeciliyiDuzenle()
        {
            if (_gorunum.GetFocusedRow() is IslemSatiri s) Baglam.IslemPenceresiAc(s.Id);
        }

        private void SeciliyiSil()
        {
            if (_gorunum.GetFocusedRow() is not IslemSatiri s) return;
            if (XtraMessageBox.Show(Baglam.AnaForm, $"{s.Tarih:dd.MM.yyyy} tarihli {s.Tutar:N2} ₺ tutarındaki \"{s.Kategori}\" işlemi kalıcı olarak silinsin mi?",
                    "İşlemi Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            if (Baglam.Guvenli(() => Baglam.Finans.IslemSil(s.Id)))
            {
                Baglam.VeriDegistiBildir();
                Baglam.Bildir("İşlem silindi", $"{s.Kategori} • {s.Tutar:N2} ₺", BildirimTuru.Bilgi);
            }
        }

        private void MenuGoster(System.Drawing.Point nokta)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Düzenle", null, (_, _) => SeciliyiDuzenle());
            menu.Items.Add("Sil", null, (_, _) => SeciliyiSil());
            menu.Show(_izgara, nokta);
        }

        private void SabitleriAktar()
        {
            int adet = 0;
            if (!Baglam.Guvenli(() => adet = Baglam.Finans.TekrarlayanlariOlustur(Baglam.Ay, Baglam.Yil))) return;
            if (adet > 0) Baglam.VeriDegistiBildir();
            Baglam.Bildir("Sabit işlemler", adet == 0
                ? $"{Baglam.DonemAdi} için aktarılacak yeni sabit işlem yok."
                : $"{adet} sabit işlem {Baglam.DonemAdi} dönemine aktarıldı.", adet == 0 ? BildirimTuru.Bilgi : BildirimTuru.Basari);
        }

        /// <summary>Görünen (filtrelenmiş) kayıtları Excel dosyasına yazar.</summary>
        public void ExcelAktar()
        {
            if (YenilenmeliMi) Gosterildi();
            using var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"islemler_{Baglam.Yil}_{Baglam.Ay:00}.xlsx" };
            if (dlg.ShowDialog(Baglam.AnaForm) != DialogResult.OK) return;
            if (Baglam.Guvenli(() => _izgara.ExportToXlsx(dlg.FileName)))
                Baglam.Bildir("Excel hazır", System.IO.Path.GetFileName(dlg.FileName));
        }
    }
}
