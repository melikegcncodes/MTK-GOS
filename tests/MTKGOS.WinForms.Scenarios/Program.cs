using System.IO;
using System.Text.Json;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using MTKGOS.Application.Appearance;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms;
using MTKGOS.WinForms.Appearance;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        System.Windows.Forms.Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        System.Windows.Forms.Application.EnableVisualStyles();
        // Keep a real Windows message loop alive across test forms. Closing the
        // last form otherwise removes the synchronization context between tests.
        var exitCode = 1;
        using var host = new Form { ShowInTaskbar = false, Opacity = 0, Width = 1, Height = 1 };
        host.Shown += (_, _) => host.BeginInvoke(() =>
        {
            try { exitCode = RunScenarios(args); }
            finally { host.Close(); }
        });
        System.Windows.Forms.Application.Run(host);
        return exitCode;
    }

    private static int RunScenarios(string[] args)
    {
        if (args.Length == 2 && args[0] == "--live-ai-evidence") return DeliveryUiScenarios.Evidence(args[1], liveAi: true);
        if (args.Length == 2 && args[0] == "--delivery-evidence") return DeliveryUiScenarios.Evidence(args[1]);
        if (args.Length == 2 && args[0] == "--evidence") return ReportEvidence.Run(args[1]);
        if (args.Length == 2 && args[0] == "--visual-preview") return VisualPreview.Run(args[1]);
        if (args.Length == 2 && args[0] == "--performance") return StartupProbe.Run(args[1]);
        if (args.Length == 2 && args[0] == "--accounts-evidence") return AccountUiScenarios.Evidence(args[1]);
        var folder = Path.Combine(Path.GetTempPath(), "mtkgos-theme-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var store = new AppearanceStore(folder);
        var passed = 0; var failed = 0;
        void Check(bool value) { if (!value) throw new InvalidOperationException("Beklenen tema durumu oluşmadı."); }
        void Test(string title, Action action)
        {
            try { action(); passed++; Console.WriteLine("PASS: " + title); }
            catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL: " + title + ": " + ex); }
        }
        Control.CheckForIllegalCrossThreadCalls = true;
        DataLoadingScenarios.Run(Test, Check, folder);
        AccountUiScenarios.Run(Test, Check, folder);
        DeliveryUiScenarios.Run(Test, Check, folder);
        PurchaseFeedbackScenarios.Run(Test, Check, folder);
        Test("Yeni kullanıcı açık temayla başlar", () =>
        { var loaded = store.Load(); Check(loaded.Settings.Theme == AppTheme.Light && loaded.Warning is null); });
        Test("Tema yeni bağlantıda korunur", () =>
        { store.Save(new AppAppearance { Theme = AppTheme.Dark }); Check(new AppearanceStore(folder).Load().Settings.Theme == AppTheme.Dark); });
        Test("Geçersiz tema eski dosyayı değiştirmez", () =>
        {
            var before = File.ReadAllBytes(store.SettingsPath);
            try { store.Save(new AppAppearance { Theme = (AppTheme)999 }); throw new InvalidOperationException("Ret bekleniyordu."); }
            catch (ArgumentException) { }
            Check(before.SequenceEqual(File.ReadAllBytes(store.SettingsPath)));
        });
        Test("Önceki sürümün marka/logo alanları kullanılmadan tema korunur", () =>
        {
            File.WriteAllText(store.SettingsPath, "{\"Theme\":1,\"ApplicationName\":\"Old\",\"LogoFileName\":\"missing.png\",\"AccentArgb\":0}");
            var loaded = store.Load(); Check(loaded.Settings.Theme == AppTheme.Dark && loaded.Warning is null);
            store.Save(loaded.Settings); var json = File.ReadAllText(store.SettingsPath);
            Check(!json.Contains("Logo") && !json.Contains("ApplicationName") && !json.Contains("Accent"));
        });
        Test("Bozuk ve aşırı büyük ayar dosyası korunarak varsayılan açılır", () =>
        {
            foreach (var bad in new[] { "{broken", new string('x', 70000), "{\"Theme\":999}" })
            { File.WriteAllText(store.SettingsPath, bad); var loaded = store.Load(); Check(loaded.Warning is not null && loaded.Settings.Theme == AppTheme.Light && File.ReadAllText(store.SettingsPath) == bad); }
        });
        Test("Üç temada kartlar belirgin, Tema ve PDF düğmeleri farklı ölçeklerde kesilmez", () =>
        {
            foreach (var pair in new[] { (AppTheme.Light, "Office 2019 Colorful"), (AppTheme.Dark, "Office 2019 Black"), (AppTheme.Blue, "Office 2019 Black") })
            {
                Console.WriteLine("CHECK: " + pair.Item1);
                store.Save(new AppAppearance { Theme = pair.Item1 });
                using var form = new MainForm(store); Console.WriteLine("CHECK: form hazır"); form.SetupUserFeatures();
                Console.WriteLine("CHECK: stil hazır");
                Check(UserLookAndFeel.Default.ActiveSkinName == pair.Item2 && form.Text.StartsWith("MTK-GOS"));
                var header = form.Controls.Find("pnlHeader", true).OfType<PanelControl>().Single();
                var button = form.Controls.Find("btnTheme", true).OfType<SimpleButton>().Single();
                var card = form.Controls.Find("pnlPartsMetric", true).OfType<PanelControl>().Single();
                var content = form.Controls.Find("pnlContent", true).OfType<PanelControl>().Single();
                Check(card.Appearance.Options.UseBackColor && card.Appearance.BackColor.ToArgb() != content.Appearance.BackColor.ToArgb());
                var pdfButton = form.Controls.Find("btnExportPdf", true).OfType<SimpleButton>().Single();
                Check(form.Controls.Find("btnExportExcel", true).Length == 0 && form.Controls.Find("picApplicationLogo", true).Length == 0);
                void CheckLayout()
                {
                    form.LayoutThemeActions();
                    Check(button.Height > button.Font.Height && button.Top >= 0 && button.Bottom <= header.ClientSize.Height);
                    Check(button.Left >= 0 && button.Right <= button.Parent!.ClientSize.Width);
                    Check(pdfButton.Top >= 0 && pdfButton.Bottom <= header.ClientSize.Height && pdfButton.Right <= button.Left);
                }
                CheckLayout(); form.Scale(new SizeF(2, 2)); form.PerformLayout(); CheckLayout();
                form.Scale(new SizeF(.75f, .75f)); form.PerformLayout(); CheckLayout();
                using var dialog = new AppearanceDialog(store.Load().Settings, store);
                Check(dialog.Controls.OfType<ComboBoxEdit>().Single().Properties.Items.Count == 3);
                Check(!dialog.Controls.OfType<PictureEdit>().Any() && !dialog.Controls.OfType<ColorPickEdit>().Any());
            }
        });
        Test("PDF geçerli filtreyi uygular, boş tabloyu reddeder ve kilitli hedefi korur", () =>
        {
            using var grid = new DevExpress.XtraGrid.GridControl();
            using var view = new DevExpress.XtraGrid.Views.Grid.GridView(grid);
            using var host = new XtraForm(); host.Controls.Add(grid);
            grid.MainView = view; grid.Size = new Size(900, 400);
            grid.DataSource = new[] { new { Kod = "DEMO-A", Stok = 7, Esik = 10 }, new { Kod = "DEMO-B", Stok = 5, Esik = 2 } };
            host.Show(); System.Windows.Forms.Application.DoEvents();
            grid.CreateControl(); grid.ForceInitialize(); view.PopulateColumns();
            view.ActiveFilterString = "[Stok] < [Esik]";
            var path = Path.Combine(folder, "kritik-stok.pdf");
            MTKGOS.WinForms.Export.PdfReportExporter.Export(grid, "Kritik Stok", path);
            var before = File.ReadAllBytes(path); Check(System.Text.Encoding.ASCII.GetString(before, 0, 5) == "%PDF-" && view.DataRowCount == 1);
            using (var locked = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                try { MTKGOS.WinForms.Export.PdfReportExporter.Export(grid, "Kritik Stok", path); throw new InvalidOperationException("Ret bekleniyordu."); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            Check(before.SequenceEqual(File.ReadAllBytes(path)) && Directory.GetFiles(folder, ".mtkgos-report-*").Length == 0);
            view.ActiveFilterString = "[Stok] < 0";
            try { MTKGOS.WinForms.Export.PdfReportExporter.Export(grid, "Boş", path); throw new InvalidOperationException("Ret bekleniyordu."); }
            catch (ArgumentException) { }
            Check(before.SequenceEqual(File.ReadAllBytes(path)));
        });
        Test("Yazma kilidinde eski tercih kaybolmaz ve geçici dosya temizlenir", () =>
        {
            store.Save(new AppAppearance { Theme = AppTheme.Blue }); var before = File.ReadAllBytes(store.SettingsPath);
            using (var locked = File.Open(store.SettingsPath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                try { store.Save(new AppAppearance { Theme = AppTheme.Dark }); throw new InvalidOperationException("Ret bekleniyordu."); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            Check(before.SequenceEqual(File.ReadAllBytes(store.SettingsPath)) && Directory.GetFiles(folder, "*.tmp").Length == 0);
        });
        Test("Görsel düzenleme kontrol ebeveynlerini, tablo görünümünü ve veri kaynağını korur; menü seçimi sayfayı izler", () =>
        {
            store.Save(new AppAppearance { Theme = AppTheme.Blue });
            using var form = new MainForm(store);
            var grids = new[] { "grdParts", "grdStockMovements", "grdContacts", "grdCompatibility", "grdVehicles", "grdSaleCart", "grdSalesHistory", "grdAiStock" }
                .Select(n => form.Controls.Find(n, true).OfType<DevExpress.XtraGrid.GridControl>().Single()).ToArray();
            var before = grids.Select(g => (g.Parent, g.Dock, g.MainView, g.DataSource)).ToArray();
            form.SetupUserFeatures(); form.SetupUserFeatures();
            for (var i = 0; i < grids.Length; i++) Check(before[i] == (grids[i].Parent, grids[i].Dock, grids[i].MainView, grids[i].DataSource));
            var sales = form.Controls.Find("pnlSales", true).OfType<PanelControl>().Single();
            form.ShowDataPage(sales, "Satışlar");
            var selected = form.Controls.Find("btnSales", true).OfType<SimpleButton>().Single();
            var other = form.Controls.Find("btnParts", true).OfType<SimpleButton>().Single();
            Check(selected.Appearance.BackColor.ToArgb() != other.Appearance.BackColor.ToArgb());
            Check(selected.ImageOptions.SvgImage is not null && form.Controls.Find("lblApplicationFooter", true).Length == 1);
            form.ShowDataPage(form.Controls.Find("pnlContacts", true).OfType<PanelControl>().Single(), "Tedarikçiler");
            var supplier = form.Controls.Find("btnSuppliers", true).OfType<SimpleButton>().Single();
            Check(supplier.Appearance.BackColor.ToArgb() != selected.Appearance.BackColor.ToArgb());
        });
        Test("Windows başlığı üç temada ve handle yenilendiğinde paleti izler; doğal pencere düğmeleri korunur", () => WindowFrameScenario.Run(store));
        File.WriteAllText(Path.Combine(folder, "result.json"), JsonSerializer.Serialize(new { passed, failed, folder }));
        Console.WriteLine($"{passed}/{passed + failed} Windows arayüz senaryosu başarılı. Çıktı: {folder}");
        return failed == 0 ? 0 : 1;
    }
}
