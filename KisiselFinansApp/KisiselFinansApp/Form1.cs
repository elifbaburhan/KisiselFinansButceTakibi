using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;
using KisiselFinansApp.Models;
using KisiselFinansApp.Services;
using KisiselFinansApp.UI;

namespace KisiselFinansApp
{
    public partial class Form1 : RibbonForm
    {
        private readonly GelismisFinansServisi _servis = new();
        private int? _seciliKayitId;
        private bool _yukleniyor;

        private static readonly CultureInfo Tr = new("tr-TR");
        private static readonly string[] AyAdlari = Tr.DateTimeFormat.MonthNames.Take(12).ToArray();

        private static readonly Color RenkGelir = Color.FromArgb(46, 160, 90);
        private static readonly Color RenkGider = Color.FromArgb(214, 69, 65);
        private static readonly Color RenkNet = Color.FromArgb(40, 120, 200);
        private static readonly Color RenkOran = Color.FromArgb(220, 150, 30);
        private static readonly Color RenkTaksit = Color.FromArgb(140, 100, 190);

        // Ribbon
        private RibbonControl _ribbon = null!;
        private BarEditItem _beAy = null!;
        private BarEditItem _beYil = null!;
        private BarStaticItem _siDurum = null!;
        private BarStaticItem _siKayitSayisi = null!;
        private BarCheckItem _bciKaranlik = null!;

        // Özet kartları
        private LabelControl _lblGelir = null!;
        private LabelControl _lblGider = null!;
        private LabelControl _lblNet = null!;
        private LabelControl _lblOran = null!;
        private LabelControl _lblTaksit = null!;

        // İşlem formu
        private LayoutControlGroup _grpIslem = null!;
        private RadioGroup _rgTur = null!;
        private ComboBoxEdit _cmbKategori = null!;
        private ComboBoxEdit _cmbHesap = null!;
        private ImageComboBoxEdit _cmbOdeme = null!;
        private SpinEdit _spnTutar = null!;
        private DateEdit _dtpTarih = null!;
        private TextEdit _txtNot = null!;
        private CheckEdit _chkTaksitli = null!;
        private SpinEdit _spnTaksitSayisi = null!;
        private SimpleButton _btnEkle = null!;
        private SimpleButton _btnGuncelle = null!;
        private SimpleButton _btnSil = null!;

        // Tanımlar
        private TextEdit _txtEkAlan = null!;
        private SpinEdit _spnEkTutar = null!;

        // Izgaralar
        private GridControl _gridKayitlar = null!;
        private GridView _viewKayitlar = null!;
        private GridControl _gridHesaplar = null!;
        private GridView _viewHesaplar = null!;
        private GridControl _gridHesapGecmisi = null!;
        private LabelControl _lblHesapBaslik = null!;
        private GridControl _gridKategori = null!;
        private GridControl _gridLimit = null!;
        private GridControl _gridKumbara = null!;
        private GridControl _gridSabit = null!;
        private GridControl _gridTrend = null!;

        public Form1()
        {
            InitializeComponent();
            ArayuzuKur();
            DuzenlemeModu(null);
            VerileriYukle();
        }

        private int SeciliAy => Math.Max(1, Array.IndexOf(AyAdlari, _beAy.EditValue?.ToString()) + 1);
        private int SeciliYil => Convert.ToInt32(_beYil.EditValue ?? DateTime.Today.Year);

        #region Arayüz kurulumu

        private void ArayuzuKur()
        {
            Text = "Kişisel Finans ve Bütçe Takibi";
            ClientSize = new Size(1360, 820);
            MinimumSize = new Size(1150, 700);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;

            RibbonKur();

            var pnlIcerik = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(10)
            };

            var anaSplit = new SplitContainerControl
            {
                Dock = DockStyle.Fill,
                FixedPanel = SplitFixedPanel.Panel1,
                SplitterPosition = 330
            };
            anaSplit.Panel1.Controls.Add(IslemFormuOlustur());

            var sagSplit = new SplitContainerControl
            {
                Dock = DockStyle.Fill,
                FixedPanel = SplitFixedPanel.Panel2,
                SplitterPosition = 430
            };
            sagSplit.Panel1.Controls.Add(KayitlarGrubuOlustur());
            sagSplit.Panel2.Controls.Add(AnalizSekmeleriOlustur());
            anaSplit.Panel2.Controls.Add(sagSplit);

            pnlIcerik.Controls.Add(anaSplit);
            pnlIcerik.Controls.Add(OzetKartlariOlustur());

            Controls.Add(pnlIcerik);
            Controls.Add(StatusBar);
            Controls.Add(_ribbon);
        }

        private void RibbonKur()
        {
            _ribbon = new RibbonControl
            {
                RibbonStyle = RibbonControlStyle.Office2019,
                ShowApplicationButton = DefaultBoolean.False,
                ShowToolbarCustomizeItem = false,
                ShowQatLocationSelector = false,
                ShowPageHeadersMode = ShowPageHeadersMode.Show,
                ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden
            };
            Ribbon = _ribbon;

            var bm = _ribbon.Manager;

            // --- Ana Sayfa
            var sayfaAna = new RibbonPage("Ana Sayfa");
            _ribbon.Pages.Add(sayfaAna);

            var repAy = new RepositoryItemComboBox { TextEditStyle = TextEditStyles.DisableTextEditor };
            repAy.Items.AddRange(AyAdlari);
            var repYil = new RepositoryItemSpinEdit { IsFloatValue = false, MinValue = 2000, MaxValue = 2100 };
            repYil.EditMask = "0000";
            _ribbon.RepositoryItems.AddRange(new RepositoryItem[] { repAy, repYil });

            _beAy = new BarEditItem(bm, repAy) { Caption = "Ay", EditWidth = 110, EditValue = AyAdlari[DateTime.Today.Month - 1] };
            _beYil = new BarEditItem(bm, repYil) { Caption = "Yıl", EditWidth = 110, EditValue = DateTime.Today.Year };
            _beAy.EditValueChanged += (_, _) => { if (!_yukleniyor) VerileriYukle(); };
            _beYil.EditValueChanged += (_, _) => { if (!_yukleniyor) VerileriYukle(); };

            var bbiBugun = Buton(bm, "Bu Ay", SvgIkonlar.Takvim, () =>
            {
                _yukleniyor = true;
                _beAy.EditValue = AyAdlari[DateTime.Today.Month - 1];
                _beYil.EditValue = DateTime.Today.Year;
                _yukleniyor = false;
                VerileriYukle();
            });
            var bbiYenile = Buton(bm, "Yenile", SvgIkonlar.Yenile, VerileriYukle);

            var grpDonem = new RibbonPageGroup("Dönem") { AllowTextClipping = false };
            grpDonem.ItemLinks.Add(_beAy);
            grpDonem.ItemLinks.Add(_beYil);
            grpDonem.ItemLinks.Add(bbiBugun, true);
            grpDonem.ItemLinks.Add(bbiYenile);
            sayfaAna.Groups.Add(grpDonem);

            var grpIslem = new RibbonPageGroup("İşlem");
            grpIslem.ItemLinks.Add(Buton(bm, "Yeni İşlem", SvgIkonlar.Ekle, FormuTemizle));
            grpIslem.ItemLinks.Add(Buton(bm, "Seçiliyi Sil", SvgIkonlar.Sil, KayitSil));
            grpIslem.ItemLinks.Add(Buton(bm, "Sabitleri Aktar", SvgIkonlar.Otomasyon, SabitleriAktar,
                "Tanımlı sabit (tekrarlayan) gelir/giderleri seçili aya işler."), true);
            sayfaAna.Groups.Add(grpIslem);

            var grpVeri = new RibbonPageGroup("Veri");
            grpVeri.ItemLinks.Add(Buton(bm, "Excel'e Aktar", SvgIkonlar.Excel, ExcelAktar));
            grpVeri.ItemLinks.Add(Buton(bm, "CSV", SvgIkonlar.Belge, CsvAktar, "Tüm kayıtları CSV olarak dışa aktar."));
            grpVeri.ItemLinks.Add(Buton(bm, "JSON Yedek", SvgIkonlar.Kaydet, JsonAktar, "Tüm kayıtların JSON yedeğini al."));
            grpVeri.ItemLinks.Add(Buton(bm, "JSON İçe Aktar", SvgIkonlar.KlasorAc, JsonIceAktar, "JSON yedeğindeki kayıtları ekle."));
            grpVeri.ItemLinks.Add(Buton(bm, "Yazdır", SvgIkonlar.Yazdir, () => _gridKayitlar.ShowRibbonPrintPreview()), true);
            sayfaAna.Groups.Add(grpVeri);

            // --- Görünüm
            var sayfaGorunum = new RibbonPage("Görünüm");
            _ribbon.Pages.Add(sayfaGorunum);

            _bciKaranlik = new BarCheckItem(bm) { Caption = "Karanlık Tema" };
            _bciKaranlik.ImageOptions.SvgImage = SvgIkonlar.Tema;
            _bciKaranlik.RibbonStyle = RibbonItemStyles.Large;
            _bciKaranlik.CheckedChanged += (_, _) => TemaDegistir();

            var grpTema = new RibbonPageGroup("Tema");
            grpTema.ItemLinks.Add(_bciKaranlik);
            grpTema.ItemLinks.Add(new SkinDropDownButtonItem(bm));
            grpTema.ItemLinks.Add(new SkinPaletteDropDownButtonItem(bm));
            sayfaGorunum.Groups.Add(grpTema);

            // --- Durum çubuğu
            var statusBar = new RibbonStatusBar { Ribbon = _ribbon };
            _siDurum = new BarStaticItem { Caption = "Hazır" };
            _siKayitSayisi = new BarStaticItem { Caption = "0 kayıt", Alignment = BarItemLinkAlignment.Right };
            _ribbon.Items.AddRange(new BarItem[] { _siDurum, _siKayitSayisi });
            statusBar.ItemLinks.Add(_siDurum);
            statusBar.ItemLinks.Add(_siKayitSayisi);
            StatusBar = statusBar;
        }

        private static BarButtonItem Buton(BarManager bm, string baslik, DevExpress.Utils.Svg.SvgImage ikon, Action eylem, string? ipucu = null)
        {
            var b = new BarButtonItem(bm, baslik) { RibbonStyle = RibbonItemStyles.Large };
            b.ImageOptions.SvgImage = ikon;
            if (ipucu != null) b.Hint = ipucu;
            b.ItemClick += (_, _) => eylem();
            return b;
        }

        private Control OzetKartlariOlustur()
        {
            var tablo = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 92,
                ColumnCount = 5,
                RowCount = 1,
                Padding = new Padding(0, 0, 0, 10),
                BackColor = Color.Transparent
            };
            for (int i = 0; i < 5; i++) tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));

            _lblGelir = Kart(tablo, 0, "Toplam Gelir", RenkGelir);
            _lblGider = Kart(tablo, 1, "Toplam Gider", RenkGider);
            _lblNet = Kart(tablo, 2, "Net Bakiye", RenkNet);
            _lblOran = Kart(tablo, 3, "Tasarruf Oranı", RenkOran);
            _lblTaksit = Kart(tablo, 4, "Yaklaşan Taksit Yükü (3 ay)", RenkTaksit);
            return tablo;
        }

        private static LabelControl Kart(TableLayoutPanel tablo, int kolon, string baslik, Color vurgu)
        {
            var kart = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(kolon == 0 ? 0 : 5, 0, kolon == 4 ? 0 : 5, 0)
            };

            var serit = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = vurgu };

            var ic = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 8, 8, 6) };

            var lblBaslik = new LabelControl { Text = baslik, Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 20 };
            lblBaslik.Appearance.Font = new Font("Segoe UI", 9f);
            lblBaslik.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;

            var lblDeger = new LabelControl { Text = "—", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            lblDeger.Appearance.Font = new Font("Segoe UI Semibold", 17f);
            lblDeger.Appearance.ForeColor = vurgu;
            lblDeger.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            ic.Controls.Add(lblDeger);
            ic.Controls.Add(lblBaslik);
            kart.Controls.Add(ic);
            kart.Controls.Add(serit);
            tablo.Controls.Add(kart, kolon, 0);
            return lblDeger;
        }

        private Control IslemFormuOlustur()
        {
            var lc = new LayoutControl { Dock = DockStyle.Fill };
            lc.BeginUpdate();
            lc.OptionsView.UseDefaultDragAndDropRendering = false;
            lc.AllowCustomization = false;

            _rgTur = new RadioGroup { Height = 30 };
            _rgTur.Properties.Columns = 2;
            _rgTur.Properties.Items.Add(new RadioGroupItem("Gider", "Gider"));
            _rgTur.Properties.Items.Add(new RadioGroupItem("Gelir", "Gelir"));
            _rgTur.EditValue = "Gider";
            _rgTur.EditValueChanged += (_, _) => KategorileriDoldur(null);

            _cmbKategori = new ComboBoxEdit();
            _cmbKategori.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

            _cmbHesap = new ComboBoxEdit();
            _cmbHesap.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

            _cmbOdeme = new ImageComboBoxEdit();
            OdemeYontemleriniEkle(_cmbOdeme.Properties);
            _cmbOdeme.EditValue = OdemeYontemi.BankaKarti;

            _spnTutar = new SpinEdit();
            _spnTutar.Properties.MinValue = 0;
            _spnTutar.Properties.MaxValue = 100_000_000;
            _spnTutar.Properties.Increment = 50;
            _spnTutar.Properties.DisplayFormat.FormatType = FormatType.Numeric;
            _spnTutar.Properties.DisplayFormat.FormatString = "N2";
            _spnTutar.Properties.EditFormat.FormatType = FormatType.Numeric;
            _spnTutar.Properties.EditFormat.FormatString = "N2";

            _dtpTarih = new DateEdit { DateTime = DateTime.Today };

            _txtNot = new TextEdit();
            _txtNot.Properties.NullValuePrompt = "İsteğe bağlı açıklama";

            _chkTaksitli = new CheckEdit { Text = "Taksitli (ay)" };
            _spnTaksitSayisi = new SpinEdit { Value = 3, Enabled = false };
            _spnTaksitSayisi.Properties.IsFloatValue = false;
            _spnTaksitSayisi.Properties.MinValue = 2;
            _spnTaksitSayisi.Properties.MaxValue = 36;
            _chkTaksitli.CheckedChanged += (_, _) => _spnTaksitSayisi.Enabled = _chkTaksitli.Checked;

            _btnEkle = FormButonu("Ekle", SvgIkonlar.Ekle, KayitEkle);
            _btnGuncelle = FormButonu("Güncelle", SvgIkonlar.Kaydet, KayitGuncelle);
            _btnSil = FormButonu("Sil", SvgIkonlar.Sil, KayitSil);
            var btnTemizle = FormButonu("Temizle", SvgIkonlar.Temizle, FormuTemizle);

            var root = lc.Root;
            root.GroupBordersVisible = false;
            root.EnableIndentsWithoutBorders = DefaultBoolean.True;

            _grpIslem = root.AddGroup("Yeni İşlem");
            _grpIslem.AddItem("Tür", _rgTur);
            _grpIslem.AddItem("Kategori", _cmbKategori);
            _grpIslem.AddItem("Hesap", _cmbHesap);
            _grpIslem.AddItem("Ödeme", _cmbOdeme);
            _grpIslem.AddItem("Tutar (₺)", _spnTutar);
            _grpIslem.AddItem("Tarih", _dtpTarih);
            _grpIslem.AddItem("Not", _txtNot);
            var itmTaksitli = _grpIslem.AddItem(string.Empty, _chkTaksitli);
            itmTaksitli.TextVisible = false;
            var itmTaksitSayisi = new LayoutControlItem { Control = _spnTaksitSayisi, TextVisible = false };
            _grpIslem.AddItem(itmTaksitSayisi, itmTaksitli, DevExpress.XtraLayout.Utils.InsertType.Right);
            ButonSatiriEkle(_grpIslem, _btnEkle, _btnGuncelle);
            ButonSatiriEkle(_grpIslem, _btnSil, btnTemizle);

            // Tanımlar
            _txtEkAlan = new TextEdit();
            _txtEkAlan.Properties.NullValuePrompt = "Kategori / kumbara / sabit adı";
            _spnEkTutar = new SpinEdit { Value = 2500 };
            _spnEkTutar.Properties.MinValue = 0;
            _spnEkTutar.Properties.MaxValue = 100_000_000;
            _spnEkTutar.Properties.Increment = 100;
            _spnEkTutar.Properties.DisplayFormat.FormatType = FormatType.Numeric;
            _spnEkTutar.Properties.DisplayFormat.FormatString = "N2";

            var btnKategori = FormButonu("Kategori Ekle", null, KategoriEkle,
                "Yazılan adı, seçili türde (Gelir/Gider) yeni kategori olarak ekler.");
            var btnLimit = FormButonu("Limit Kaydet", null, LimitKaydet,
                "Tutar alanını aylık bütçe limiti olarak kaydeder. Ad boşsa seçili kategori kullanılır.");
            var btnKumbara = FormButonu("Kumbara", null, KumbaraEkle,
                "Kumbara yoksa oluşturur (Tutar = hedef). İşlem formundaki tutar kumbaraya eklenir.");
            var btnSabit = FormButonu("Sabit Ekle", null, SabitEkle,
                "Form bilgileriyle her ay tekrarlayan bir işlem tanımlar (Tutar = aylık tutar).");

            var grpTanim = root.AddGroup("Tanımlar");
            grpTanim.AddItem("Ad", _txtEkAlan);
            grpTanim.AddItem("Tutar (₺)", _spnEkTutar);
            ButonSatiriEkle(grpTanim, btnKategori, btnLimit);
            ButonSatiriEkle(grpTanim, btnKumbara, btnSabit);

            root.AddItem(new EmptySpaceItem());

            lc.EndUpdate();
            return lc;
        }

        private static void ButonSatiriEkle(LayoutControlGroup grup, SimpleButton sol, SimpleButton sag)
        {
            var itmSol = grup.AddItem(string.Empty, sol);
            itmSol.TextVisible = false;
            var itmSag = new LayoutControlItem { Control = sag, TextVisible = false };
            grup.AddItem(itmSag, itmSol, DevExpress.XtraLayout.Utils.InsertType.Right);
        }

        private static SimpleButton FormButonu(string metin, DevExpress.Utils.Svg.SvgImage? ikon, Action eylem, string? ipucu = null)
        {
            var b = new SimpleButton { Text = metin, Height = 30 };
            if (ikon != null)
            {
                b.ImageOptions.SvgImage = ikon;
                b.ImageOptions.SvgImageSize = new Size(16, 16);
            }
            if (ipucu != null) b.ToolTip = ipucu;
            b.Click += (_, _) => eylem();
            return b;
        }

        private static void OdemeYontemleriniEkle(RepositoryItemImageComboBox rep)
        {
            rep.Items.Add(new ImageComboBoxItem("Nakit", OdemeYontemi.Nakit));
            rep.Items.Add(new ImageComboBoxItem("Banka Kartı", OdemeYontemi.BankaKarti));
            rep.Items.Add(new ImageComboBoxItem("Kredi Kartı", OdemeYontemi.KrediKarti));
        }

        private Control KayitlarGrubuOlustur()
        {
            var grp = new GroupControl { Text = "Dönem İşlemleri", Dock = DockStyle.Fill };

            _viewKayitlar = YeniView(salt: true);
            _viewKayitlar.OptionsView.ShowGroupPanel = true;
            _viewKayitlar.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
            _viewKayitlar.OptionsView.ShowAutoFilterRow = true;
            _viewKayitlar.OptionsFind.AlwaysVisible = true;
            _viewKayitlar.OptionsFind.ShowFindButton = false;
            _viewKayitlar.OptionsFind.ShowClearButton = false;
            _viewKayitlar.OptionsFind.FindNullPrompt = "Kayıtlarda ara (not, hesap, kategori)...";
            _viewKayitlar.OptionsView.ShowFooter = true;

            _gridKayitlar = new GridControl { Dock = DockStyle.Fill, MainView = _viewKayitlar };
            _gridKayitlar.ViewCollection.Add(_viewKayitlar);

            var repOdeme = new RepositoryItemImageComboBox();
            OdemeYontemleriniEkle(repOdeme);
            _gridKayitlar.RepositoryItems.Add(repOdeme);

            var colTarih = Kolon(_viewKayitlar, nameof(FinansKaydi.Tarih), "Tarih", 85);
            colTarih.DisplayFormat.FormatType = FormatType.DateTime;
            colTarih.DisplayFormat.FormatString = "dd.MM.yyyy";
            colTarih.SortOrder = DevExpress.Data.ColumnSortOrder.Descending;
            Kolon(_viewKayitlar, nameof(FinansKaydi.Tur), "Tür", 60);
            Kolon(_viewKayitlar, nameof(FinansKaydi.Kategori), "Kategori", 130);
            Kolon(_viewKayitlar, nameof(FinansKaydi.HesapAdi), "Hesap", 110);
            Kolon(_viewKayitlar, nameof(FinansKaydi.OdemeYontemi), "Ödeme", 90).ColumnEdit = repOdeme;
            var colTutar = ParaKolonu(_viewKayitlar, nameof(FinansKaydi.Tutar), "Tutar", 100);
            Kolon(_viewKayitlar, nameof(FinansKaydi.TaksitSayisi), "Taksit", 65);
            Kolon(_viewKayitlar, nameof(FinansKaydi.Not), "Not", 160);

            _viewKayitlar.Columns[nameof(FinansKaydi.Kategori)].Summary.Add(DevExpress.Data.SummaryItemType.Count, nameof(FinansKaydi.Kategori), "{0} kayıt");

            _viewKayitlar.CustomColumnDisplayText += (_, e) =>
            {
                if (e.Column.FieldName != nameof(FinansKaydi.TaksitSayisi) || e.ListSourceRowIndex < 0) return;
                if (_viewKayitlar.GetListSourceRowCellValue(e.ListSourceRowIndex, nameof(FinansKaydi.TaksitliMi)) is true)
                    e.DisplayText = $"{e.Value} taksit";
                else
                    e.DisplayText = "Tek çekim";
            };

            RenkKurali(_viewKayitlar, colTutar, $"[{nameof(FinansKaydi.Tur)}] = 'Gelir'", "Green Text");
            RenkKurali(_viewKayitlar, colTutar, $"[{nameof(FinansKaydi.Tur)}] = 'Gider'", "Red Text");

            _viewKayitlar.RowClick += (_, e) => { if (e.RowHandle >= 0) SeciliKaydiAl(); };
            _viewKayitlar.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter) SeciliKaydiAl();
                else if (e.KeyCode == Keys.Delete) { SeciliKaydiAl(); KayitSil(); }
            };

            grp.Controls.Add(_gridKayitlar);
            return grp;
        }

        private Control AnalizSekmeleriOlustur()
        {
            var tab = new XtraTabControl { Dock = DockStyle.Fill };

            // Hesaplar
            var tabHesap = new XtraTabPage { Text = "Hesaplar", Padding = new Padding(4) };
            _viewHesaplar = YeniView(salt: true);
            _gridHesaplar = Izgara(_viewHesaplar);
            _gridHesaplar.Dock = DockStyle.Top;
            _gridHesaplar.Height = 170;
            Kolon(_viewHesaplar, nameof(HesapSatiri.Hesap), "Hesap", 160);
            var colBakiye = ParaKolonu(_viewHesaplar, nameof(HesapSatiri.Bakiye), "Bakiye", 110);
            RenkKurali(_viewHesaplar, colBakiye, $"[{nameof(HesapSatiri.Bakiye)}] < 0", "Red Text");
            _viewHesaplar.FocusedRowChanged += (_, _) => SeciliHesapGecmisiniGoster();

            _lblHesapBaslik = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 34,
                Padding = new Padding(2, 10, 0, 4)
            };
            _lblHesapBaslik.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);

            var viewGecmis = YeniView(salt: true);
            _gridHesapGecmisi = Izgara(viewGecmis);
            var colGTarih = Kolon(viewGecmis, nameof(FinansKaydi.Tarih), "Tarih", 80);
            colGTarih.DisplayFormat.FormatType = FormatType.DateTime;
            colGTarih.DisplayFormat.FormatString = "dd.MM.yyyy";
            Kolon(viewGecmis, nameof(FinansKaydi.Kategori), "Kategori", 120);
            var colGTutar = ParaKolonu(viewGecmis, nameof(FinansKaydi.Tutar), "Tutar", 90);
            Kolon(viewGecmis, nameof(FinansKaydi.Not), "Not", 120);
            RenkKurali(viewGecmis, colGTutar, $"[{nameof(FinansKaydi.Tur)}] = 'Gelir'", "Green Text");
            RenkKurali(viewGecmis, colGTutar, $"[{nameof(FinansKaydi.Tur)}] = 'Gider'", "Red Text");

            tabHesap.Controls.Add(_gridHesapGecmisi);
            tabHesap.Controls.Add(_lblHesapBaslik);
            tabHesap.Controls.Add(_gridHesaplar);

            // Kategori dağılımı
            var viewKat = YeniView(salt: true);
            _gridKategori = Izgara(viewKat);
            Kolon(viewKat, nameof(KategoriSatiri.Kategori), "Kategori", 140);
            ParaKolonu(viewKat, nameof(KategoriSatiri.Tutar), "Tutar", 100);
            Kolon(viewKat, nameof(KategoriSatiri.Pay), "Pay", 140).ColumnEdit = IlerlemeCubugu(_gridKategori);
            viewKat.OptionsView.ShowFooter = true;
            viewKat.Columns[nameof(KategoriSatiri.Tutar)].Summary.Add(DevExpress.Data.SummaryItemType.Sum, nameof(KategoriSatiri.Tutar), "{0:N2} ₺");

            // Bütçe limitleri
            var viewLimit = YeniView(salt: true);
            _gridLimit = Izgara(viewLimit);
            Kolon(viewLimit, nameof(ButceEsikDurumu.Kategori), "Kategori", 120);
            ParaKolonu(viewLimit, nameof(ButceEsikDurumu.Harcanan), "Harcanan", 90);
            ParaKolonu(viewLimit, nameof(ButceEsikDurumu.Limit), "Limit", 90);
            var colKullanim = Kolon(viewLimit, nameof(ButceEsikDurumu.KullanimYuzdesi), "Kullanım", 120);
            colKullanim.ColumnEdit = IlerlemeCubugu(_gridLimit);
            RenkKurali(viewLimit, null, $"[{nameof(ButceEsikDurumu.KullanimYuzdesi)}] >= 90", "Red Fill, Red Text");
            RenkKurali(viewLimit, null, $"[{nameof(ButceEsikDurumu.KullanimYuzdesi)}] >= 75 And [{nameof(ButceEsikDurumu.KullanimYuzdesi)}] < 90", "Yellow Fill, Yellow Text");

            // Kumbaralar
            var viewKumbara = YeniView(salt: true);
            _gridKumbara = Izgara(viewKumbara);
            Kolon(viewKumbara, nameof(BirikimKumbarasi.Ad), "Kumbara", 130);
            ParaKolonu(viewKumbara, nameof(BirikimKumbarasi.MevcutTutar), "Biriken", 90);
            ParaKolonu(viewKumbara, nameof(BirikimKumbarasi.HedefTutar), "Hedef", 90);
            Kolon(viewKumbara, nameof(BirikimKumbarasi.TamamlanmaOrani), "İlerleme", 120).ColumnEdit = IlerlemeCubugu(_gridKumbara);

            // Sabitler
            var viewSabit = YeniView(salt: true);
            _gridSabit = Izgara(viewSabit);
            Kolon(viewSabit, nameof(TekrarlayanSabit.Baslik), "Başlık", 120);
            Kolon(viewSabit, nameof(TekrarlayanSabit.Tur), "Tür", 55);
            Kolon(viewSabit, nameof(TekrarlayanSabit.Kategori), "Kategori", 110);
            ParaKolonu(viewSabit, nameof(TekrarlayanSabit.Tutar), "Tutar", 85);
            Kolon(viewSabit, nameof(TekrarlayanSabit.AyinGunu), "Gün", 45);

            // Trend
            var viewTrend = YeniView(salt: true);
            _gridTrend = Izgara(viewTrend);
            Kolon(viewTrend, nameof(TrendSatiri.Donem), "Dönem", 80);
            ParaKolonu(viewTrend, nameof(TrendSatiri.Gelir), "Gelir", 100);
            ParaKolonu(viewTrend, nameof(TrendSatiri.Gider), "Gider", 100);
            var colTrendNet = ParaKolonu(viewTrend, nameof(TrendSatiri.Net), "Net", 100);
            RenkKurali(viewTrend, colTrendNet, $"[{nameof(TrendSatiri.Net)}] < 0", "Red Text");
            RenkKurali(viewTrend, colTrendNet, $"[{nameof(TrendSatiri.Net)}] > 0", "Green Text");

            tab.TabPages.Add(tabHesap);
            tab.TabPages.Add(Sekme("Kategori Dağılımı", _gridKategori));
            tab.TabPages.Add(Sekme("Bütçe Limitleri", _gridLimit));
            tab.TabPages.Add(Sekme("Kumbaralar", _gridKumbara));
            tab.TabPages.Add(Sekme("Sabitler", _gridSabit));
            tab.TabPages.Add(Sekme("6 Aylık Trend", _gridTrend));
            return tab;
        }

        private static XtraTabPage Sekme(string baslik, Control icerik)
        {
            var sayfa = new XtraTabPage { Text = baslik, Padding = new Padding(4) };
            sayfa.Controls.Add(icerik);
            return sayfa;
        }

        private static GridView YeniView(bool salt)
        {
            var v = new GridView();
            v.OptionsBehavior.Editable = !salt;
            v.OptionsView.ShowGroupPanel = false;
            v.OptionsView.ShowIndicator = false;
            v.OptionsView.ColumnAutoWidth = true;
            v.OptionsView.EnableAppearanceEvenRow = true;
            v.OptionsSelection.EnableAppearanceFocusedCell = false;
            v.FocusRectStyle = DrawFocusRectStyle.RowFullFocus;
            v.RowHeight = 26;
            return v;
        }

        private static GridControl Izgara(GridView view)
        {
            var g = new GridControl { Dock = DockStyle.Fill, MainView = view };
            g.ViewCollection.Add(view);
            return g;
        }

        private static GridColumn Kolon(GridView view, string alan, string baslik, int genislik)
        {
            var c = view.Columns.AddVisible(alan, baslik);
            c.Width = genislik;
            return c;
        }

        private static GridColumn ParaKolonu(GridView view, string alan, string baslik, int genislik)
        {
            var c = Kolon(view, alan, baslik, genislik);
            c.DisplayFormat.FormatType = FormatType.Numeric;
            c.DisplayFormat.FormatString = "{0:N2} ₺";
            c.DisplayFormat.Format = Tr;
            c.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
            c.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Far;
            return c;
        }

        private static RepositoryItemProgressBar IlerlemeCubugu(GridControl grid)
        {
            var rep = new RepositoryItemProgressBar
            {
                ShowTitle = true,
                PercentView = false,
                Minimum = 0,
                Maximum = 100,
                DisplayFormat = { FormatType = FormatType.Numeric, FormatString = "%{0:0}" }
            };
            rep.CustomDisplayText += (_, e) => e.DisplayText = $"%{Convert.ToDouble(e.Value):0}";
            grid.RepositoryItems.Add(rep);
            return rep;
        }

        private static void RenkKurali(GridView view, GridColumn? kolon, string ifade, string hazirStil)
        {
            var kural = new GridFormatRule
            {
                Column = kolon,
                ApplyToRow = kolon == null,
                Rule = new FormatConditionRuleExpression { Expression = ifade, PredefinedName = hazirStil }
            };
            view.FormatRules.Add(kural);
        }

        #endregion

        #region Veri yükleme

        private void VerileriYukle()
        {
            int ay = SeciliAy;
            int yil = SeciliYil;

            KategorileriDoldur(_servis.SonKategori);

            var hesaplar = _servis.HesapBakiyeleriniGetir();
            string? oncekiHesap = (_viewHesaplar.GetFocusedRow() as HesapSatiri)?.Hesap;

            string? formHesap = _cmbHesap.SelectedItem?.ToString() ?? _servis.SonHesapAdi;
            _cmbHesap.Properties.Items.Clear();
            _cmbHesap.Properties.Items.AddRange(hesaplar.Keys.ToArray());
            _cmbHesap.SelectedItem = formHesap;
            if (_cmbHesap.SelectedIndex < 0 && _cmbHesap.Properties.Items.Count > 0) _cmbHesap.SelectedIndex = 0;
            if (!_seciliKayitId.HasValue) _cmbOdeme.EditValue = _servis.SonOdemeYontemi;

            _gridHesaplar.DataSource = hesaplar.Select(h => new HesapSatiri(h.Key, h.Value)).ToList();
            if (oncekiHesap != null)
            {
                int handle = _viewHesaplar.LocateByValue(nameof(HesapSatiri.Hesap), oncekiHesap);
                if (handle >= 0) _viewHesaplar.FocusedRowHandle = handle;
            }

            var ozet = _servis.AylikOzetHazirla(ay, yil);
            _lblGelir.Text = $"{ozet.ToplamGelir:N2} ₺";
            _lblGider.Text = $"{ozet.ToplamGider:N2} ₺";
            _lblNet.Text = $"{ozet.NetBakiye:N2} ₺";
            _lblNet.Appearance.ForeColor = ozet.NetBakiye < 0 ? RenkGider : RenkNet;
            _lblOran.Text = $"%{ozet.TasarrufOrani:0.0}";
            _lblTaksit.Text = $"{ozet.GelecekAyTaksitYuku:N2} ₺";

            decimal toplamGider = ozet.ToplamGider;
            _gridKategori.DataSource = ozet.KategoriDagilimi
                .Where(x => x.Value > 0)
                .OrderByDescending(x => x.Value)
                .Select(x => new KategoriSatiri(x.Key, x.Value, toplamGider <= 0 ? 0 : (double)(x.Value / toplamGider * 100m)))
                .ToList();

            _gridLimit.DataSource = _servis.EsikDurumlariniGetir(ay, yil).OrderByDescending(x => x.KullanimYuzdesi).ToList();
            _gridKumbara.DataSource = _servis.KumbaralariGetir().ToList();
            _gridSabit.DataSource = _servis.SabitleriGetir().ToList();
            _gridTrend.DataSource = ozet.AylikTrend
                .Select(x => new TrendSatiri(x.Key, x.Value.Gelir, x.Value.Gider, x.Value.Gelir - x.Value.Gider))
                .ToList();

            SeciliHesapGecmisiniGoster();
            TabloyuDoldur();
        }

        private void KategorileriDoldur(string? tercih)
        {
            string tur = _rgTur.EditValue?.ToString() ?? "Gider";
            string? onceki = tercih ?? _cmbKategori.SelectedItem?.ToString();

            var kategoriler = _servis.KategorileriGetir(tur);
            if (kategoriler.Count == 0) kategoriler = _servis.KategorileriGetir();

            _cmbKategori.Properties.Items.Clear();
            _cmbKategori.Properties.Items.AddRange(kategoriler.Select(k => k.Ad).ToArray());
            _cmbKategori.SelectedItem = onceki;
            if (_cmbKategori.SelectedIndex < 0 && _cmbKategori.Properties.Items.Count > 0) _cmbKategori.SelectedIndex = 0;
        }

        private void SeciliHesapGecmisiniGoster()
        {
            if (_viewHesaplar.GetFocusedRow() is not HesapSatiri hesap)
            {
                _lblHesapBaslik.Text = "Hesap hareketlerini görmek için bir hesap seçin";
                _gridHesapGecmisi.DataSource = null;
                return;
            }

            var hareketler = _servis.HesapGecmisiniGetir(hesap.Hesap);
            decimal harcama = hareketler.Where(x => x.Tur == "Gider").Sum(x => x.Tutar);
            _lblHesapBaslik.Text = $"{hesap.Hesap} hareketleri  •  Toplam harcama: {harcama:N2} ₺";
            _gridHesapGecmisi.DataSource = hareketler;
        }

        private void TabloyuDoldur()
        {
            int ay = SeciliAy;
            int yil = SeciliYil;
            var bas = new DateTime(yil, ay, 1);
            var bit = new DateTime(yil, ay, DateTime.DaysInMonth(yil, ay));

            var liste = _servis.Filtrele(bas, bit, null, null, null, null);
            _gridKayitlar.DataSource = liste;
            _siKayitSayisi.Caption = $"{AyAdlari[ay - 1]} {yil}  •  {liste.Count} kayıt";
        }

        #endregion

        #region İşlem formu

        private FinansKaydi FormdanKayitOlustur()
        {
            int taksit = Convert.ToInt32(_spnTaksitSayisi.Value);
            return new FinansKaydi
            {
                Tur = _rgTur.EditValue?.ToString() ?? "Gider",
                Kategori = _cmbKategori.SelectedItem?.ToString() ?? "Market / Gıda",
                HesapAdi = _cmbHesap.SelectedItem?.ToString() ?? "Vadesiz Hesap",
                OdemeYontemi = _cmbOdeme.EditValue is OdemeYontemi o ? o : OdemeYontemi.BankaKarti,
                Tutar = _spnTutar.Value,
                Tarih = _dtpTarih.DateTime,
                Not = _txtNot.Text,
                TaksitliMi = _chkTaksitli.Checked,
                TaksitSayisi = _chkTaksitli.Checked ? taksit : 1,
                KalanTaksitAy = _chkTaksitli.Checked ? taksit : 0
            };
        }

        private void DuzenlemeModu(int? id)
        {
            _seciliKayitId = id;
            _grpIslem.Text = id.HasValue ? $"İşlemi Düzenle (#{id})" : "Yeni İşlem";
            _btnGuncelle.Enabled = id.HasValue;
            _btnSil.Enabled = id.HasValue;
        }

        private void FormuTemizle()
        {
            DuzenlemeModu(null);
            _spnTutar.Value = 0;
            _txtNot.Text = string.Empty;
            _chkTaksitli.Checked = false;
            _dtpTarih.DateTime = DateTime.Today;
            _viewKayitlar.ClearSelection();
            _spnTutar.Focus();
        }

        private void SeciliKaydiAl()
        {
            if (_viewKayitlar.GetFocusedRow() is not FinansKaydi kayit) return;

            _rgTur.EditValue = kayit.Tur;
            KategorileriDoldur(kayit.Kategori);
            _cmbHesap.SelectedItem = kayit.HesapAdi;
            _cmbOdeme.EditValue = kayit.OdemeYontemi;
            _spnTutar.Value = kayit.Tutar;
            _dtpTarih.DateTime = kayit.Tarih;
            _txtNot.Text = kayit.Not;
            _chkTaksitli.Checked = kayit.TaksitliMi;
            _spnTaksitSayisi.Value = Math.Max(2, kayit.TaksitSayisi);
            DuzenlemeModu(kayit.Id);
        }

        private void KayitEkle()
        {
            Guvenli(() =>
            {
                _servis.KayitEkle(FormdanKayitOlustur());
                FormuTemizle();
                VerileriYukle();
                Durum("İşlem eklendi.");
            });
        }

        private void KayitGuncelle()
        {
            if (!_seciliKayitId.HasValue) return;
            Guvenli(() =>
            {
                var kayit = FormdanKayitOlustur();
                if (kayit.Tutar <= 0) throw new ArgumentException("Tutar sıfırdan büyük olmalıdır.");
                kayit.Id = _seciliKayitId.Value;
                _servis.KayitGuncelle(kayit);
                FormuTemizle();
                VerileriYukle();
                Durum("Kayıt güncellendi.");
            });
        }

        private void KayitSil()
        {
            if (!_seciliKayitId.HasValue)
            {
                Durum("Silmek için önce listeden bir kayıt seçin.");
                return;
            }

            if (XtraMessageBox.Show(this, $"#{_seciliKayitId} numaralı kayıt silinsin mi?", "Kaydı Sil",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            Guvenli(() =>
            {
                _servis.KayitSil(_seciliKayitId.Value);
                FormuTemizle();
                VerileriYukle();
                Durum("Kayıt silindi.");
            });
        }

        #endregion

        #region Tanımlar

        private void KategoriEkle()
        {
            Guvenli(() =>
            {
                string ad = _txtEkAlan.Text.Trim();
                _servis.KategoriEkleVeyaDuzenle(null, ad, _rgTur.EditValue?.ToString() ?? "Gider");
                _txtEkAlan.Text = string.Empty;
                KategorileriDoldur(ad);
                VerileriYukle();
                Durum($"\"{ad}\" kategorisi eklendi.");
            });
        }

        private void LimitKaydet()
        {
            Guvenli(() =>
            {
                string kat = string.IsNullOrWhiteSpace(_txtEkAlan.Text)
                    ? (_cmbKategori.SelectedItem?.ToString() ?? string.Empty)
                    : _txtEkAlan.Text.Trim();
                _servis.LimitKaydet(kat, _spnEkTutar.Value);
                _txtEkAlan.Text = string.Empty;
                VerileriYukle();
                Durum($"{kat} için {_spnEkTutar.Value:N2} ₺ limit kaydedildi.");
            });
        }

        private void KumbaraEkle()
        {
            if (string.IsNullOrWhiteSpace(_txtEkAlan.Text))
            {
                Durum("Kumbara için bir ad girin.");
                return;
            }
            Guvenli(() =>
            {
                _servis.KumbaraEkleVeyaParaEkle(_txtEkAlan.Text.Trim(), _spnEkTutar.Value > 0 ? _spnEkTutar.Value : 20000m, _spnTutar.Value);
                _txtEkAlan.Text = string.Empty;
                VerileriYukle();
                Durum("Kumbara güncellendi.");
            });
        }

        private void SabitEkle()
        {
            if (string.IsNullOrWhiteSpace(_txtEkAlan.Text))
            {
                Durum("Sabit işlem için bir başlık girin.");
                return;
            }
            Guvenli(() =>
            {
                _servis.SabitEkle(new TekrarlayanSabit
                {
                    Baslik = _txtEkAlan.Text.Trim(),
                    Tur = _rgTur.EditValue?.ToString() ?? "Gider",
                    Kategori = _cmbKategori.SelectedItem?.ToString() ?? "Kira / Faturalar",
                    HesapAdi = _cmbHesap.SelectedItem?.ToString() ?? "Vadesiz Hesap",
                    OdemeYontemi = _cmbOdeme.EditValue is OdemeYontemi o ? o : OdemeYontemi.BankaKarti,
                    Tutar = _spnEkTutar.Value > 0 ? _spnEkTutar.Value : 1000m,
                    AyinGunu = Math.Clamp(_dtpTarih.DateTime.Day, 1, 28)
                });
                _txtEkAlan.Text = string.Empty;
                VerileriYukle();
                Durum("Sabit işlem eklendi.");
            });
        }

        private void SabitleriAktar()
        {
            Guvenli(() =>
            {
                int adet = _servis.TekrarlayanlariOlustur(SeciliAy, SeciliYil);
                VerileriYukle();
                Durum($"{adet} sabit işlem {AyAdlari[SeciliAy - 1]} {SeciliYil} dönemine aktarıldı.");
            });
        }

        #endregion

        #region Dışa / içe aktarma ve tema

        private void ExcelAktar()
        {
            using var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"finans_{SeciliYil}_{SeciliAy:00}.xlsx" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            Guvenli(() =>
            {
                _gridKayitlar.ExportToXlsx(dlg.FileName);
                Durum("Görünen kayıtlar Excel'e aktarıldı.");
            });
        }

        private void CsvAktar()
        {
            using var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "finans_verileri.csv" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            Guvenli(() =>
            {
                _servis.CsvDisaAktar(dlg.FileName);
                Durum("CSV dışa aktarıldı.");
            });
        }

        private void JsonAktar()
        {
            using var dlg = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "finans_yedek.json" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            Guvenli(() =>
            {
                _servis.JsonDisaAktar(dlg.FileName);
                Durum("JSON yedeği alındı.");
            });
        }

        private void JsonIceAktar()
        {
            using var dlg = new OpenFileDialog { Filter = "JSON (*.json)|*.json" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            Guvenli(() =>
            {
                int adet = _servis.JsonIceAktar(dlg.FileName);
                VerileriYukle();
                Durum($"{adet} kayıt içe aktarıldı.");
            });
        }

        private void TemaDegistir()
        {
            bool karanlik = _bciKaranlik.Checked;
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, karanlik ? "Darkness" : "Freshness");
            Durum(karanlik ? "Karanlık tema etkin." : "Açık tema etkin.");
        }

        #endregion

        private void Durum(string mesaj) => _siDurum.Caption = $"{DateTime.Now:HH:mm}  •  {mesaj}";

        private void Guvenli(Action eylem)
        {
            try
            {
                eylem();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(this, ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    internal sealed record HesapSatiri(string Hesap, decimal Bakiye);
    internal sealed record KategoriSatiri(string Kategori, decimal Tutar, double Pay);
    internal sealed record TrendSatiri(string Donem, decimal Gelir, decimal Gider, decimal Net);
}
