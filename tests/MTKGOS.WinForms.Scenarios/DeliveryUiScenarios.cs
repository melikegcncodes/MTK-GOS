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
    internal static void Run(Action<string, Action> test, Action<bool> check, string folder, string? evidence = null, bool liveAi = false)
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
            await services.Sales.CheckoutAsync(new(Guid.NewGuid(), customer, [new(part.Id, 1, part.SalePrice)]));
            var vehicle = await services.Compatibility.CreateVehicleAsync(new("Örnek Marka", "Model A"));
            var filter = (await services.Catalog.ListPartsAsync()).Single(x => x.Code == "FILTRE-01");
            await services.Compatibility.CreateLinkAsync(new(filter.Id, vehicle, "1.6", 2018, 2024));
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
        test("Üç temada seçili stok durumu rengini korur; işlem düğmeleri Yenile ile hizalanır", () =>
        {
            Wait(Open(form, "OpenCatalogAsync"));
            var grid = Get<GridControl>(form, "grdParts"); var view = (GridView)grid.MainView;
            foreach (var theme in new[] { AppTheme.Light, AppTheme.Dark, AppTheme.Blue })
            {
                typeof(MainForm).GetMethod("ApplyTheme", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(form, [new AppAppearance { Theme = theme }]);
                foreach (var status in new[] { "Tükendi", "Kritik", "Yeterli" })
                {
                    var handle = view.LocateByValue(nameof(PartRow.StockStatus), status);
                    view.ClearSelection(); view.FocusedRowHandle = handle; view.SelectRow(handle); grid.Focus(); grid.Refresh();
                    System.Windows.Forms.Application.DoEvents();
                    var cell = ((DevExpress.XtraGrid.Views.Grid.ViewInfo.GridViewInfo)view.GetViewInfo()).GetGridCellInfo(handle, view.Columns[nameof(PartRow.StockStatus)]);
                    var point = grid.PointToScreen(new Point(cell.Bounds.Right - 6, cell.Bounds.Top + cell.Bounds.Height / 2));
                    using var bitmap = new Bitmap(form.Width, form.Height);
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        var dc = graphics.GetHdc(); try { PrintWindow(form.Handle, dc, 2); } finally { graphics.ReleaseHdc(dc); }
                    }
                    var pixel = bitmap.GetPixel(point.X - form.Left, point.Y - form.Top);
                    var expected = ColorTranslator.FromHtml(theme == AppTheme.Light
                        ? status == "Tükendi" ? "#FDE8EC" : status == "Kritik" ? "#FFF4CC" : "#DDF5E8"
                        : status == "Tükendi" ? "#582433" : status == "Kritik" ? "#564216" : "#164234");
                    check(Math.Abs(pixel.R - expected.R) < 3 && Math.Abs(pixel.G - expected.G) < 3 && Math.Abs(pixel.B - expected.B) < 3);
                }
                if (evidence is not null)
                {
                    Capture(form, evidence, "selected-" + theme);
                    MTKGOS.WinForms.Export.PdfReportExporter.Export(grid, "Stok Durumları " + theme, Path.Combine(evidence, "stok-" + theme + ".pdf"));
                }
            }
            void CheckButton(string name, string reference)
            {
                var button = Get<SimpleButton>(form, name); var refresh = Get<SimpleButton>(form, reference);
                check(button.Size == refresh.Size && button.Top == refresh.Top && button.Right <= button.Parent!.ClientSize.Width && !button.Bounds.IntersectsWith(refresh.Bounds));
            }
            CheckButton("btnManageCategories", "btnRefreshParts");
            Wait(Open(form, "OpenSalesAsync")); CheckButton("btnCancelSale", "btnRefreshSales");
            form.Scale(new SizeF(1.25f, 1.25f)); form.PerformLayout(); CheckButton("btnCancelSale", "btnRefreshSales");
            form.Scale(new SizeF(.8f, .8f)); form.PerformLayout();
            Wait(Open(form, "OpenCompatibilityAsync"));
            var originalSize = form.Size;
            var toolbar = Get<PanelControl>(form, "pnlCompatibilityToolbar");
            var filterControls = new Control[] { Get<SearchControl>(form, "searchCompatibility"),
                Get<LookUpEdit>(form, "lookUpVehicleFilter"), Get<LabelControl>(form, "lblCompatibilityYearFilterCaption"),
                Get<SpinEdit>(form, "spinCompatibilityFilterYear"), Get<SimpleButton>(form, "btnNewCompatibility"),
                Get<SimpleButton>(form, "btnRefreshCompatibility"), Get<SimpleButton>(form, "btnClearCompatibilityFilters") };
            void CheckCompatibilityToolbar()
            {
                form.PerformLayout(); toolbar.PerformLayout(); System.Windows.Forms.Application.DoEvents();
                foreach (var control in filterControls)
                    check(control.Visible && control.Width > 0 && control.Height > 0 && toolbar.ClientRectangle.Contains(control.Bounds));
                foreach (var name in new[] { "btnSaveCompatibility", "btnDeleteCompatibility" })
                {
                    Control button = Get<SimpleButton>(form, name);
                    var rectangle = button.RectangleToScreen(button.ClientRectangle);
                    check(button.Visible && rectangle.Width > 0 && rectangle.Height > 0);
                    for (var parent = button.Parent; parent is not null; parent = parent.Parent)
                        check(parent.RectangleToScreen(parent.ClientRectangle).Contains(rectangle));
                }
                for (var i = 0; i < filterControls.Length; i++)
                    for (var j = i + 1; j < filterControls.Length; j++)
                        check(!filterControls[i].Bounds.IntersectsWith(filterControls[j].Bounds));
            }
            foreach (var width in new[] { form.MinimumSize.Width, 1900, originalSize.Width })
            { form.Size = new Size(width, originalSize.Height); CheckCompatibilityToolbar(); }
            form.Scale(new SizeF(1.25f, 1.25f)); CheckCompatibilityToolbar();
            form.Scale(new SizeF(.8f, .8f)); form.Size = originalSize; CheckCompatibilityToolbar();
            Get<SearchControl>(form, "searchCompatibility").Text = "Eşleşmeyen filtre";
            Get<SpinEdit>(form, "spinCompatibilityFilterYear").Value = 2030;
            check(((GridView)Get<GridControl>(form, "grdCompatibility").MainView).DataRowCount == 0);
            Get<SimpleButton>(form, "btnClearCompatibilityFilters").PerformClick();
            check(Get<SearchControl>(form, "searchCompatibility").Text == "" &&
                Get<SpinEdit>(form, "spinCompatibilityFilterYear").Value == 0 &&
                Get<LookUpEdit>(form, "lookUpVehicleFilter").EditValue is null &&
                ((GridView)Get<GridControl>(form, "grdCompatibility").MainView).DataRowCount == 1);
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
            var supplierRow = ((IEnumerable<MTKGOS.Application.Contacts.ContactRow>)supplier.Properties.DataSource).Single();
            var stockPart = ((IEnumerable<PartRow>)Get<LookUpEdit>(form, "lookUpStockPart").Properties.DataSource).Single(x => x.Code == "FILTRE-01");
            var stockQuantity = Get<SpinEdit>(form, "spinMovementQuantity");
            var stockReference = Get<MemoEdit>(form, "memoMovementReference");
            Get<LookUpEdit>(form, "lookUpStockPart").EditValue = null;
            supplier.EditValue = supplierRow.Id; stockQuantity.Value = 1;
            var submit = typeof(MainForm).GetMethod("SubmitStockAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            try { Wait((Task)submit.Invoke(form, [true])!); throw new InvalidOperationException("Parça seçilmeden kayıt reddedilmeliydi."); }
            catch (MTKGOS.Domain.Exceptions.BusinessRuleException) { }
            check(supplier.EditValue is Guid retained && retained == supplierRow.Id);
            using (var dismiss = new System.Windows.Forms.Timer { Interval = 20 })
            {
                dismiss.Tick += (_, _) =>
                {
                    var dialog = System.Windows.Forms.Application.OpenForms.Cast<Form>().FirstOrDefault(x => x.Text == "MTK-GOS" && !ReferenceEquals(x, form));
                    if (dialog is not null) { dialog.DialogResult = DialogResult.OK; dialog.Close(); }
                };
                dismiss.Start(); Get<LookUpEdit>(form, "lookUpStockPart").EditValue = stockPart.Id;
                stockQuantity.Value = 1; stockReference.Text = "Arayüz tedarikçili giriş";
                Wait((Task)submit.Invoke(form, [true])!);
                check(supplier.EditValue is null);
                stockReference.Text = "Arayüz sonraki manuel giriş";
                Wait((Task)submit.Invoke(form, [true])!);
                dismiss.Stop();
            }
            var movements = Wait(Task.Run(() => services.Stock.ListMovementsAsync()));
            check(movements.Single(x => x.Reference == "Arayüz tedarikçili giriş").SupplierId == supplierRow.Id);
            check(movements.Single(x => x.Reference == "Arayüz sonraki manuel giriş").SupplierId is null);
            check(Wait(Task.Run(() => services.Catalog.ListPartsAsync())).Single(x => x.Id == stockPart.Id).StockQuantity == stockPart.StockQuantity + 2);
            Wait(Open(form, "OpenSalesAsync"));
            var history = Get<GridControl>(form, "grdSalesHistory");
            check(((IEnumerable<SaleSummary>)history.DataSource).Any(x => x.IsCancelled) && Get<SimpleButton>(form, "btnCancelSale").Visible);
            Capture(form, evidence, "05-satis-iptali");
            Wait(Open(form, "OpenAiAsync"));
            var question = Get<TextEdit>(form, "txtAiQuestion"); check(question.Visible && question.Bottom <= question.Parent!.ClientSize.Height && question.Top >= 0 && question.Right <= question.Parent.ClientSize.Width && question.Properties.MaxLength == 400);
            question.Text = "Hangi parçaya öncelik vermeliyim?";
            check(Get<MemoEdit>(form, "memoAiResult").Text == "");
            Capture(form, evidence, "06-ai-soru");
            if (liveAi)
            {
                Get<SimpleButton>(form, "btnAskAi").PerformClick();
                Pump(() => !Get<SimpleButton>(form, "btnCancelAi").Enabled);
                var status = Get<LabelControl>(form, "lblAiStatus").Text;
                var response = Get<MemoEdit>(form, "memoAiResult").Text;
                if (!status.StartsWith("Canlı yanıt") || response.Length == 0)
                    throw new InvalidOperationException("Canlı AI denemesi: " + status);
                check(!response.Contains("###") && !response.Contains("**"));
                Capture(form, evidence, "08-ai-canli");
                File.WriteAllText(Path.Combine(evidence!, "live-ai-result.json"), System.Text.Json.JsonSerializer.Serialize(new { status, response, capturedAtUtc = DateTimeOffset.UtcNow }));
            }
            Wait(Open(form, "OpenCatalogAsync"));
            MTKGOS.WinForms.Export.PdfReportExporter.Export(Get<GridControl>(form, "grdParts"), "Parça Kataloğu", Path.Combine(evidence ?? folder, "MTK-GOS-Parca-Katalogu.pdf"));
        });
        if (evidence is not null)
        {
            Wait(Open(form, "OpenCompatibilityAsync")); Capture(form, evidence, "10-arac-uyumlulugu");
            var contactsMethod = typeof(MainForm).GetMethod("OpenContactsAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            Wait((Task)contactsMethod.Invoke(form, [ContactKind.Customer])!); Capture(form, evidence, "11-musteriler");
            Wait((Task)contactsMethod.Invoke(form, [ContactKind.Supplier])!); Capture(form, evidence, "12-tedarikciler");
            Wait(Open(form, "OpenSalesAsync")); Capture(form, evidence, "13-satislar");
            store.Save(new AppAppearance { Theme = AppTheme.Light });
            using var light = new PreviewForm(store, path, services) { Size = new Size(1468, 855) }; light.Show();
            Wait(Open(light, "RefreshDashboardAsync")); Capture(light, evidence, "07-acik-tema"); light.Close();
        }
        form.Close();
    }
    internal static int Evidence(string directory, bool liveAi = false)
    {
        Directory.CreateDirectory(directory); var errors = 0; var passed = 0;
        Run((name, action) => { try { action(); passed++; Console.WriteLine("PASS: " + name); } catch (Exception ex) { errors++; Console.Error.WriteLine("FAIL: " + name + ": " + ex); } },
            value => { if (!value) throw new InvalidOperationException("Teslim kontrolü başarısız."); }, directory, directory, liveAi);
        Console.WriteLine($"{passed}/{passed + errors} teslim ekranı başarılı."); return errors == 0 ? 0 : 1;
    }
}
