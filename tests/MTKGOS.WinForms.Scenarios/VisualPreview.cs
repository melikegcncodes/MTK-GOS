using System.IO;
using System.Drawing.Imaging;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Appearance;
using MTKGOS.Application.Sales;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms;

// Ayrı test penceresi ve sentetik veri: kullanıcının DB'sini/API'sini başlatmaz.
internal static class VisualPreview
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr handle, IntPtr context, uint flags);
    private sealed class PreviewForm(AppearanceStore store) : MainForm(store)
    {
        protected override void OnShown(EventArgs e) => SetupUserFeatures();
    }

    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        var store = new AppearanceStore(Path.Combine(folder, "preview-preferences"));
        foreach (var theme in new[] { AppTheme.Blue, AppTheme.Dark, AppTheme.Light })
        {
            store.Save(new AppAppearance { Theme = theme });
            using var form = new PreviewForm(store) { StartPosition = FormStartPosition.CenterScreen };
            form.Show(); System.Windows.Forms.Application.DoEvents();
            T Get<T>(string name) where T : Control => form.Controls.Find(name, true).OfType<T>().Single();
            var grid = Get<GridControl>("grdSaleCart");
            grid.DataSource = new[] { new CartRow(Guid.NewGuid(), "DEMO-A", "Satış Denemesi A", 2, 100m) };
            grid.ForceInitialize(); var view = (GridView)grid.MainView; view.PopulateColumns();
            view.Columns["PartId"].Visible = false;
            foreach (var (field, caption) in new[] { ("Code", "Parça Kodu"), ("Name", "Parça Adı"), ("Quantity", "Adet"), ("UnitPrice", "Birim Fiyat (TL)"), ("LineTotal", "Satır Toplamı (TL)") }) view.Columns[field].Caption = caption;
            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            foreach (var field in new[] { "UnitPrice", "LineTotal" })
            {
                view.Columns[field].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                view.Columns[field].DisplayFormat.FormatString = "n2";
            }
            var history = Get<GridControl>("grdSalesHistory");
            history.DataSource = new[] { new { SatisNo = "S-DEMO-400", Musteri = "Demo Müşteri", Toplam = 400m, Tarih = new DateTime(2026, 12, 22, 10, 0, 0) } };
            history.ForceInitialize(); ((GridView)history.MainView).PopulateColumns(); ((GridView)history.MainView).OptionsBehavior.Editable = false;
            ((GridView)history.MainView).OptionsView.ShowGroupPanel = false;
            var historyView = (GridView)history.MainView;
            historyView.Columns["Toplam"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            historyView.Columns["Toplam"].DisplayFormat.FormatString = "n2";
            historyView.Columns["Tarih"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            historyView.Columns["Tarih"].DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
            foreach (var name in new[] { "lookUpSaleCustomer", "lookUpSalePart" })
            {
                var lookup = Get<LookUpEdit>(name);
                lookup.Properties.DataSource = new[] { new { Id = 1, Name = name == "lookUpSaleCustomer" ? "Demo Müşteri" : "Satış Denemesi A" } };
                lookup.Properties.DisplayMember = "Name"; lookup.Properties.ValueMember = "Id"; lookup.EditValue = 1;
            }
            Get<SpinEdit>("spinSaleQuantity").Value = 2;
            Get<LabelControl>("lblSaleUnitPriceValue").Text = "100,00 TL";
            Get<LabelControl>("lblSaleTotalValue").Text = "200,00 TL";
            form.ShowDataPage(Get<PanelControl>("pnlSales"), "Satışlar");
            form.ActiveControl = grid;
            System.Windows.Forms.Application.DoEvents();
            form.Text = "MTK-GOS · Görsel kontrol · Sentetik veriler";
            using var image = new Bitmap(form.Width, form.Height);
            using (var graphics = Graphics.FromImage(image))
            {
                var context = graphics.GetHdc();
                try { if (!PrintWindow(form.Handle, context, 2)) throw new IOException("Test penceresi çizilemedi."); }
                finally { graphics.ReleaseHdc(context); }
            }
            image.Save(Path.Combine(folder, "sales-" + theme.ToString().ToLowerInvariant() + ".png"), ImageFormat.Png);
            form.Close();
        }
        Console.WriteLine("Sentetik satış önizlemeleri: " + folder);
        return 0;
    }
}
