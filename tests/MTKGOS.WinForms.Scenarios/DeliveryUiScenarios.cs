using System.Runtime.InteropServices;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Appearance;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Contacts;
using MTKGOS.Application.Sales;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.Infrastructure.Security;
using MTKGOS.Domain.Entities;
using MTKGOS.WinForms;

internal static class DeliveryUiScenarios
{
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr window, IntPtr context, uint flags);
    private sealed class PreviewForm(AppearanceStore store, string path, AdminServices services) : MainForm(store, path, services)
    { protected override void OnShown(EventArgs e) => SetupUserFeatures(); }
    private static void Pump(Func<bool> ready)
    {
        var until = DateTime.UtcNow.AddSeconds(45);
        while (!ready()) { System.Windows.Forms.Application.DoEvents(); Thread.Sleep(1); if (DateTime.UtcNow > until) throw new TimeoutException("Teslim ekranı tamamlanmadı."); }
        System.Windows.Forms.Application.DoEvents();
    }
    private static T Wait<T>(Task<T> task) { Pump(() => task.IsCompleted); return task.GetAwaiter().GetResult(); }
    private static void Wait(Task task) { Pump(() => task.IsCompleted); task.GetAwaiter().GetResult(); }
    private static T Get<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().Single();
    private static Task Open(MainForm form, string method) => (Task)typeof(MainForm).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(form, null)!;
    private static void Capture(Form form, string? folder, string name)
    {
        if (folder is null) return;
        using var image = new Bitmap(form.Width, form.Height);
        using (var graphics = Graphics.FromImage(image))
        { var dc = graphics.GetHdc(); try { if (!PrintWindow(form.Handle, dc, 2)) throw new IOException("Görüntü alınamadı."); } finally { graphics.ReleaseHdc(dc); } }
        image.Save(Path.Combine(folder, name + ".png"));
    }
    internal static void Run(Action<string, Action> test, Action<bool> check, string folder, string? evidence = null)
    {
        var path = Path.Combine(folder, "delivery-ui.db"); var services = AccountTestData.Administrator(path);
        Wait(Task.Run(async () =>
        {
            var categories = await services.Catalog.ListCategoriesAsync();
            var supplier = await services.Contacts.CreateAsync(ContactKind.Supplier, new("TED-01", "Örnek Tedarikçi", "", ""));
            var customer = await services.Contacts.CreateAsync(ContactKind.Customer, new("MUS-01", "Örnek Müşteri", "", ""));
            foreach (var item in new[] { ("FILTRE-01", "Yağ Filtresi", "Filtre", 2, 5, 150m), ("FREN-01", "Fren Balatası", "Fren", 0, 3, 450m), ("MOTOR-01", "Motor Kayışı", "Motor", 12, 3, 600m) })
            {
                var id = await services.Catalog.CreateAsync(new(item.Item1, item.Item2, categories.Single(x => x.Name == item.Item3).Id, item.Item6, item.Item5));
                if (item.Item4 > 0) await services.Stock.ReceiveFromSupplierAsync(id, item.Item4, "Örnek mal kabulü", supplier);
            }
            var part = (await services.Catalog.ListPartsAsync()).Single(x => x.Code == "MOTOR-01");
            var sale = await services.Sales.CheckoutAsync(new(Guid.NewGuid(), customer, [new(part.Id, 1, part.SalePrice)]));
            await services.Sales.CancelAsync(sale.Id, "Sunum iptal örneği", sale.Version);
        }));
        var store = new AppearanceStore(Path.Combine(folder, "delivery-appearance")); store.Save(new AppAppearance { Theme = AppTheme.Blue });
        using var form = new PreviewForm(store, path, services) { Size = new Size(1468, 855), StartPosition = FormStartPosition.Manual, Location = new Point(30, 30) };
        form.Show();
        test("Genel Bakış kritik listesini yükler; katalogda üç stok durumu ve kategori yönetimi görünür", () =>
        {
            Wait(Open(form, "RefreshDashboardAsync"));
            var dashboard = Get<GridControl>(form, "grdDashboardCritical");
            check(((GridView)dashboard.MainView).DataRowCount == 2);
            Capture(form, evidence, "01-genel-bakis");
            Wait(Open(form, "OpenCatalogAsync"));
            var grid = Get<GridControl>(form, "grdParts"); var view = (GridView)grid.MainView;
            check(view.Columns[nameof(PartRow.StockStatus)].Visible && !view.Columns[nameof(PartRow.Version)].Visible);
            check(((IEnumerable<PartRow>)grid.DataSource).Select(x => x.StockStatus).Distinct().Count() == 3);
            var button = Get<SimpleButton>(form, "btnManageCategories"); check(button.Visible && button.Right <= button.Parent!.ClientSize.Width);
            Capture(form, evidence, "02-parca-katalogu");
        });
        test("Kategori penceresinden kategori eklenir; liste güncellenir ve sürüm alanları gizlidir", () =>
        {
            using var dialog = new CategoryDialog(services.Catalog); dialog.Show(form);
            var grid = Get<GridControl>(dialog, "grdCategories"); Pump(() => ((GridView)grid.MainView).DataRowCount == 4);
            Get<TextEdit>(dialog, "txtCategoryName").Text = "Aksesuar";
            Get<SimpleButton>(dialog, "btnCategoryKaydet").PerformClick();
            Pump(() => ((GridView)grid.MainView).DataRowCount == 5);
            check(!((GridView)grid.MainView).Columns[nameof(CategoryRow.Version)].Visible);
            Capture(dialog, evidence, "03-kategoriler"); dialog.Close();
        });
        test("Tedarikçili stok, iptal durumu, PDF ve stok sorusu kontrolleri güncel ekrana bağlanır", () =>
        {
            Wait(Open(form, "OpenStockAsync"));
            var supplier = Get<LookUpEdit>(form, "lookUpStockSupplier");
            check(supplier.Visible && supplier.Bottom <= supplier.Parent!.ClientSize.Height && supplier.Right <= supplier.Parent.ClientSize.Width && supplier.Properties.DataSource is System.Collections.IEnumerable);
            var grid = Get<GridControl>(form, "grdStockMovements"); check(((GridView)grid.MainView).Columns["SupplierName"].Visible);
            Capture(form, evidence, "04-stok-tedarikci");
            Wait(Open(form, "OpenSalesAsync"));
            var history = Get<GridControl>(form, "grdSalesHistory");
            check(((IEnumerable<SaleSummary>)history.DataSource).Single().IsCancelled && Get<SimpleButton>(form, "btnCancelSale").Visible);
            Capture(form, evidence, "05-satis-iptali");
            Wait(Open(form, "OpenAiAsync"));
            var question = Get<TextEdit>(form, "txtAiQuestion"); check(question.Visible && question.Bottom <= question.Parent!.ClientSize.Height && question.Top >= 0 && question.Right <= question.Parent.ClientSize.Width && question.Properties.MaxLength == 400);
            question.Text = "Hangi parçaya öncelik vermeliyim?";
            check(Get<MemoEdit>(form, "memoAiResult").Text == "");
            Capture(form, evidence, "06-ai-soru");
            Wait(Open(form, "OpenCatalogAsync"));
            MTKGOS.WinForms.Export.PdfReportExporter.Export(Get<GridControl>(form, "grdParts"), "Parça Kataloğu", Path.Combine(evidence ?? folder, "MTK-GOS-Parca-Katalogu.pdf"));
        });
        if (evidence is not null)
        {
            store.Save(new AppAppearance { Theme = AppTheme.Light });
            using var light = new PreviewForm(store, path, services) { Size = new Size(1468, 855) }; light.Show();
            Wait(Open(light, "RefreshDashboardAsync")); Capture(light, evidence, "07-acik-tema"); light.Close();
        }
        form.Close();
    }
    internal static int Evidence(string directory)
    {
        Directory.CreateDirectory(directory); var errors = 0; var passed = 0;
        Run((name, action) => { try { action(); passed++; Console.WriteLine("PASS: " + name); } catch (Exception ex) { errors++; Console.Error.WriteLine("FAIL: " + name + ": " + ex); } },
            value => { if (!value) throw new InvalidOperationException("Teslim kontrolü başarısız."); }, directory, directory);
        Console.WriteLine($"{passed}/{passed + errors} teslim ekranı başarılı."); return errors == 0 ? 0 : 1;
    }
}
