using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using KisiselFinansApp.Models;

namespace KisiselFinansApp.UI.Bilesenler
{
    /// <summary>
    /// DevExpress GridControl'ü web tablosu görünümüne getirir: dikey çizgi yok, geniş satırlar,
    /// üzerine gelinen satır vurgusu ve renkli "hap" (badge) hücreler.
    /// </summary>
    public static class WebIzgara
    {
        public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public static (GridControl Izgara, GridView Gorunum) Olustur()
        {
            var izgara = new GridControl { Dock = DockStyle.Fill };
            var gorunum = new GridView(izgara);
            izgara.MainView = gorunum;
            izgara.ViewCollection.Add(gorunum);
            izgara.LookAndFeel.UseDefaultLookAndFeel = true;

            gorunum.BorderStyle = BorderStyles.NoBorder;
            gorunum.OptionsBehavior.Editable = false;
            gorunum.OptionsBehavior.AutoPopulateColumns = false;
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.OptionsView.ShowIndicator = false;
            gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
            gorunum.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
            gorunum.OptionsView.EnableAppearanceEvenRow = false;
            gorunum.OptionsView.ColumnAutoWidth = true;
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            gorunum.OptionsSelection.EnableAppearanceHideSelection = false;
            gorunum.OptionsSelection.EnableAppearanceHotTrackedRow = DefaultBoolean.True;
            gorunum.OptionsCustomization.AllowGroup = false;
            gorunum.OptionsCustomization.AllowColumnMoving = false;
            gorunum.OptionsMenu.EnableColumnMenu = false;
            gorunum.FocusRectStyle = DrawFocusRectStyle.None;
            gorunum.RowHeight = 40;
            gorunum.ColumnPanelRowHeight = 38;
            gorunum.OptionsView.ShowAutoFilterRow = false;
            gorunum.OptionsFind.AllowFindPanel = false;

            gorunum.Appearance.HeaderPanel.Font = Tema.KalinYazi(8.5f);
            gorunum.Appearance.HeaderPanel.ForeColor = Tema.IkincilMetin;
            gorunum.Appearance.HeaderPanel.Options.UseFont = true;
            gorunum.Appearance.HeaderPanel.Options.UseForeColor = true;
            gorunum.Appearance.Row.Font = Tema.Yazi(9.5f);
            gorunum.Appearance.Row.Options.UseFont = true;
            gorunum.Appearance.EvenRow.Options.UseBackColor = false;
            Tema.Degisti += (_, _) => gorunum.Appearance.HeaderPanel.ForeColor = Tema.IkincilMetin;

            gorunum.CustomDrawEmptyForeground += (_, e) =>
            {
                if (gorunum.RowCount > 0) return;
                using var yazi = Tema.Yazi(10f);
                using var f = new SolidBrush(Tema.IkincilMetin);
                using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                e.Cache.Graphics.DrawString("Bu dönemde gösterilecek kayıt yok", yazi, f, e.Bounds, fmt);
                e.Handled = true;
            };

            return (izgara, gorunum);
        }

        public static GridColumn Kolon(GridView v, string alan, string baslik, int genislik = 100)
        {
            var c = v.Columns.AddVisible(alan, baslik.ToUpper(Tr));
            c.Width = genislik;
            c.OptionsColumn.AllowEdit = false;
            return c;
        }

        public static GridColumn TarihKolonu(GridView v, string alan = "Tarih", string baslik = "Tarih")
        {
            var c = Kolon(v, alan, baslik, 90);
            c.DisplayFormat.FormatType = FormatType.DateTime;
            c.DisplayFormat.FormatString = "dd MMM yyyy";
            c.DisplayFormat.Format = Tr;
            return c;
        }

        public static GridColumn ParaKolonu(GridView v, string alan, string baslik, int genislik = 110)
        {
            var c = Kolon(v, alan, baslik, genislik);
            c.DisplayFormat.FormatType = FormatType.Numeric;
            c.DisplayFormat.FormatString = "{0:N2} ₺";
            c.DisplayFormat.Format = Tr;
            c.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
            c.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Far;
            c.AppearanceCell.Font = Tema.KalinYazi(9.5f);
            c.AppearanceCell.Options.UseFont = true;
            return c;
        }

        /// <summary>İşlem tutarını gelirde yeşil "+", giderde kırmızı "−" ile gösterir.</summary>
        public static void IsaretliTutar(GridView v, GridColumn tutar, string turAlani = "Tur")
        {
            v.CustomColumnDisplayText += (_, e) =>
            {
                if (e.Column != tutar || e.Value is not decimal d) return;
                bool gelir = Equals(v.GetListSourceRowCellValue(e.ListSourceRowIndex, turAlani), IslemTuru.Gelir);
                e.DisplayText = (gelir ? "+" : "−") + d.ToString("N2", Tr) + " ₺";
            };
            v.RowCellStyle += (_, e) =>
            {
                if (e.Column != tutar) return;
                bool gelir = Equals(v.GetRowCellValue(e.RowHandle, turAlani), IslemTuru.Gelir);
                e.Appearance.ForeColor = gelir ? Tema.Gelir : Tema.Gider;
            };
        }

        /// <summary>Hücre metnini renkli, yuvarlak bir rozet içinde çizer.</summary>
        /// <remarks>DevExpress DirectX modunda da çalışması için yalnızca GraphicsCache yöntemleri kullanılır.</remarks>
        public static void HapKolonu(GridView v, GridColumn kolon, Func<object?, Color> renkSecici)
        {
            v.CustomDrawCell += (_, e) =>
            {
                if (e.Column != kolon || string.IsNullOrEmpty(e.DisplayText)) return;
                Color renk = renkSecici(e.CellValue);
                e.Appearance.FillRectangle(e.Cache, e.Bounds);

                var yazi = e.Cache.GetFont(e.Appearance.Font, FontStyle.Bold);
                var olcu = e.Cache.CalcTextSize(e.DisplayText, yazi);
                int h = Math.Min(e.Bounds.Height - 6, Tema.S(24));
                var r = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + (e.Bounds.Height - h) / 2, (int)olcu.Width + Tema.S(16), h);
                var zemin = e.Cache.GetSolidBrush(Tema.Karistir(Tema.Kart, renk, Tema.Karanlik ? 0.25f : 0.14f));
                // Yuvarlak uçlu hap: iki daire + ortada dikdörtgen
                e.Cache.FillEllipse(zemin, new Rectangle(r.X, r.Y, h, h));
                e.Cache.FillEllipse(zemin, new Rectangle(r.Right - h, r.Y, h, h));
                e.Cache.FillRectangle(zemin, new Rectangle(r.X + h / 2, r.Y, r.Width - h, h));
                using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                e.Cache.DrawString(e.DisplayText, yazi, e.Cache.GetSolidBrush(renk), r, fmt);
                e.Handled = true;
            };
        }

        /// <summary>Metnin soluna renkli bir nokta koyar (kategori adları için).</summary>
        public static void NoktaliKolon(GridView v, GridColumn kolon)
        {
            v.CustomDrawCell += (_, e) =>
            {
                if (e.Column != kolon || string.IsNullOrEmpty(e.DisplayText)) return;
                e.Appearance.FillRectangle(e.Cache, e.Bounds);
                int cap = Tema.S(10);
                e.Cache.FillEllipse(e.Cache.GetSolidBrush(Tema.AdaGoreRenk(e.DisplayText)),
                    new Rectangle(e.Bounds.X + 4, e.Bounds.Y + (e.Bounds.Height - cap) / 2, cap, cap));
                var metinAlani = new Rectangle(e.Bounds.X + 4 + cap + Tema.S(8), e.Bounds.Y, e.Bounds.Width - cap - Tema.S(12), e.Bounds.Height);
                e.Appearance.DrawString(e.Cache, e.DisplayText, metinAlani);
                e.Handled = true;
            };
        }

        public static string OdemeAdi(object? deger) => deger switch
        {
            OdemeYontemi.Nakit => "Nakit",
            OdemeYontemi.BankaKarti => "Banka Kartı",
            OdemeYontemi.KrediKarti => "Kredi Kartı",
            _ => deger?.ToString() ?? string.Empty
        };

        public static void OdemeKolonu(GridView v, GridColumn kolon)
        {
            v.CustomColumnDisplayText += (_, e) =>
            {
                if (e.Column == kolon) e.DisplayText = OdemeAdi(e.Value);
            };
        }
    }
}
