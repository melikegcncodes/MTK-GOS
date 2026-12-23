using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms;
using MTKGOS.WinForms.Appearance;
using MTKGOS.WinForms.Export;
using System.IO;

internal static class ReportEvidence
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr handle, IntPtr context, uint flags);
    // Kullanıcı işlemi yapmadan mevcut listeleri ve gerçek PDF çıktısını belgeler.
    internal static int Run(string directory)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "evidence.db");
        var services = AccountTestData.Administrator(path);
        Task.Run(async () =>
        {
            if ((await services.Catalog.ListPartsAsync()).Count > 0) return;
            var category = (await services.Catalog.ListCategoriesAsync())[0].Id;
            var id = await services.Catalog.CreateAsync(new MTKGOS.Application.Catalog.PartInput("RAPOR-01", "Örnek Yağ Filtresi", category, 150m, 5));
            await services.Stock.ReceiveAsync(id, 3, "Sentetik rapor verisi");
        }).GetAwaiter().GetResult();
        using var form = new MainForm(new AppearanceStore(Path.Combine(directory, "preferences")), path, services) { StartPosition = FormStartPosition.Manual, Location = new Point(20, 20), Size = new Size(1468, 855) };
        form.Show(); Pump();
        void Capture(Control control, string name)
        {
            using var bitmap = new Bitmap(control.Width, control.Height);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                var context = graphics.GetHdc();
                try { if (!PrintWindow(control.Handle, context, 2)) throw new IOException("Pencere görüntüsü alınamadı."); }
                finally { graphics.ReleaseHdc(context); }
            }
            bitmap.Save(Path.Combine(directory, name + ".png"));
        }
        Capture(form, "01-genel-bakis");
        foreach (var item in new[] { ("btnParts", "02-parca-katalogu"), ("btnStockMovements", "03-stok-hareketleri"),
            ("btnCompatibility", "04-arac-uyumlulugu"), ("btnCustomers", "05-musteriler"),
            ("btnSuppliers", "06-tedarikciler"), ("btnSales", "07-satislar"), ("btnAiAssistant", "08-yapay-zeka") })
        {
            var button = form.Controls.Find(item.Item1, true).OfType<SimpleButton>().Single();
            button.PerformClick(); Pump(); Capture(form, item.Item2);
            if (item.Item1 == "btnParts")
            {
                var grid = form.Controls.Find("grdParts", true).OfType<GridControl>().Single();
                PdfReportExporter.Export(grid, "Parça Kataloğu", Path.Combine(directory, "MTK-GOS-Parca-Katalogu.pdf"));
            }
        }
        var store = new AppearanceStore(AppearanceStore.DefaultDirectory);
        using var dialog = new AppearanceDialog(store.Load().Settings, store);
        dialog.Show(form); Pump(); Capture(dialog, "09-tema-secimi"); dialog.Close(); form.Close();
        return 0;
    }

    private static void Pump()
    {
        var until = DateTime.UtcNow.AddSeconds(2);
        while (DateTime.UtcNow < until) { System.Windows.Forms.Application.DoEvents(); Thread.Sleep(20); }
    }
}
