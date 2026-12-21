using System.Drawing.Imaging;
using System.IO.Compression;
using System.IO;
using System.Text.Json;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Appearance;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms;
using MTKGOS.WinForms.Appearance;
using MTKGOS.WinForms.Export;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        System.Windows.Forms.Application.EnableVisualStyles();
        var folder = args.Length > 0 ? Path.GetFullPath(args[0]) : Path.Combine(Path.GetTempPath(), "mtkgos-ui-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var store = new AppearanceStore(Path.Combine(folder, "preferences"));
        var passed = 0; var failed = 0;
        void Check(bool value) { if (!value) throw new InvalidOperationException("Beklenen görünüm/çıktı durumu oluşmadı."); }
        void Test(string title, Action action)
        {
            try { action(); passed++; Console.WriteLine("PASS: " + title); }
            catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL: " + title + ": " + ex); }
        }
        Test("Yeni kullanıcı varsayılan ayarla başlar", () =>
        { var loaded = store.Load(); Check(loaded.Settings.ApplicationName == "MTK-GOS" && loaded.Warning is null); });
        Test("Ad, tema ve renk yeni store örneğinde korunur", () =>
        {
            store.Save(new AppAppearance { ApplicationName = "Melike Otomotiv", Tagline = "Deneme", Theme = AppTheme.Dark, AccentArgb = Color.Teal.ToArgb() });
            var loaded = new AppearanceStore(Path.Combine(folder, "preferences")).Load();
            Check(loaded.Settings.ApplicationName == "Melike Otomotiv" && loaded.Settings.Theme == AppTheme.Dark && loaded.Settings.AccentArgb == Color.Teal.ToArgb());
        });
        Test("Geçersiz ad veya logo yolu eski ayarı değiştirmez", () =>
        {
            var before = File.ReadAllBytes(store.SettingsPath);
            foreach (var bad in new[] { new AppAppearance { ApplicationName = " " }, new AppAppearance { LogoFileName = "../logo.png" }, new AppAppearance { Theme = (AppTheme)999 } })
            {
                try { store.Save(bad); throw new InvalidOperationException("Ret bekleniyordu."); }
                catch (ArgumentException) { }
            }
            Check(before.SequenceEqual(File.ReadAllBytes(store.SettingsPath)));
        });
        Test("Bozuk JSON varsayılana döner ve kaynak dosyayı korur", () =>
        {
            File.WriteAllText(store.SettingsPath, "{broken"); var loaded = store.Load();
            Check(loaded.Warning is not null && loaded.Settings.ApplicationName == "MTK-GOS" && File.ReadAllText(store.SettingsPath) == "{broken");
        });
        string logo = "";
        Test("Logo içe alınır, kaynak dosya silinse de yerel kopya açılır", () =>
        {
            var source = Path.Combine(folder, "source-logo.png");
            using (var bitmap = new Bitmap(64, 64)) { using var graphics = Graphics.FromImage(bitmap); graphics.Clear(Color.Teal); bitmap.Save(source, ImageFormat.Png); }
            using var loaded = LogoImages.Load(source); logo = store.AddLogo(LogoImages.EncodePng(loaded));
            File.Delete(source);
            using var copy = LogoImages.Load(store.LogoPath(logo)); Check(copy.Width == 64 && copy.Height == 64);
        });
        Test("Bozuk veya aşırı büyük resim reddedilir", () =>
        {
            var bad = Path.Combine(folder, "bad.png"); File.WriteAllText(bad, "not-an-image");
            try { using var image = LogoImages.Load(bad); throw new InvalidOperationException("Ret bekleniyordu."); }
            catch (ArgumentException) { }
            using var huge = new Bitmap(4100, 2); var large = Path.Combine(folder, "large.png"); huge.Save(large, ImageFormat.Png);
            try { using var image = LogoImages.Load(large); throw new InvalidOperationException("Ret bekleniyordu."); }
            catch (ArgumentException) { }
        });
        Test("Eksik logo ayarı güvenle açılır", () =>
        {
            var copy = store.AddLogo(File.ReadAllBytes(store.LogoPath(logo)));
            store.Save(new AppAppearance { LogoFileName = copy }); File.Delete(store.LogoPath(copy));
            var loaded = store.Load(); Check(loaded.Settings.LogoFileName == "" && loaded.Warning is not null);
        });
        Test("Üç tema mevcut; form adı, renk ve logo uygulanır", () =>
        {
            foreach (var pair in new[] { (AppTheme.Light, "Office 2019 Colorful"), (AppTheme.Dark, "Office 2019 Black"), (AppTheme.Blue, "Office 2016 Colorful") })
            {
                Console.WriteLine("CHECK: tema " + pair.Item2);
                Check(SkinManager.Default.Skins.Cast<SkinContainer>().Any(x => x.SkinName == pair.Item2));
                store.Save(new AppAppearance { ApplicationName = "Melike Otomotiv", Theme = pair.Item1, LogoFileName = logo, AccentArgb = Color.Teal.ToArgb() });
                Console.WriteLine("CHECK: form oluşturuluyor");
                using var form = new MainForm(store);
                Console.WriteLine("CHECK: görünüm bağlanıyor");
                form.SetupUserFeatures();
                Console.WriteLine("CHECK: görünüm bağlandı");
                Check(form.Text.StartsWith("Melike Otomotiv") && UserLookAndFeel.Default.ActiveSkinName == pair.Item2);
                Check(form.Controls.Find("lblBrand", true).OfType<LabelControl>().Single().Text == "Melike Otomotiv");
                Check(form.Controls.Find("picApplicationLogo", true).OfType<PictureEdit>().Single().Image is not null);
                Check(form.Controls.Find("btnExportExcel", true).OfType<SimpleButton>().Single().Appearance.BackColor.ToArgb() == Color.Teal.ToArgb());
            }
            using var dialog = new AppearanceDialog(store.Load().Settings, store);
            dialog.CreateControl();
            using var preview = new Bitmap(dialog.Width, dialog.Height);
            dialog.DrawToBitmap(preview, new Rectangle(Point.Empty, preview.Size));
            preview.Save(Path.Combine(folder, "appearance-dialog.png"), ImageFormat.Png);
        });
        using var host = new XtraForm { ClientSize = new Size(900, 400), Text = "Dışa aktarma doğrulaması" };
        using var grid = new GridControl { Dock = DockStyle.Fill, BindingContext = new BindingContext() };
        using var view = new GridView(grid); grid.MainView = view; host.Controls.Add(grid);
        host.CreateControl(); grid.CreateControl(); grid.ForceInitialize();
        grid.DataSource = new[] { new TestRow("hidden-A", "DEMO-A", "Yağ filtresi", 7, 150.75m), new TestRow("hidden-B", "DEMO-B", "Filtrelenen", 0, 50m), new TestRow("hidden-C", "DEMO-C", "=1+1", 5, 100m) };
        view.PopulateColumns(); view.Columns[nameof(TestRow.Id)].Visible = false;
        view.Columns[nameof(TestRow.Code)].Caption = "Parça Kodu"; view.Columns[nameof(TestRow.Name)].Caption = "Parça Adı";
        view.ActiveFilterString = "[Stock] > 0";
        view.OptionsPrint.AutoWidth = false;
        Test("XLSX görünür filtreli satırları sayısal hücrelerle ve formül metnini güvenle aktarır", () =>
        {
            var file = Path.Combine(folder, "filtered.xlsx"); GridExportService.Export(grid, "Parça Kataloğu", "Melike Otomotiv", file, false);
            using var zip = ZipFile.OpenRead(file);
            string Read(string name) { using var reader = new StreamReader(zip.GetEntry(name)!.Open()); return reader.ReadToEnd(); }
            var strings = Read("xl/sharedStrings.xml"); var sheet = Read("xl/worksheets/sheet1.xml");
            Check(strings.Contains("DEMO-A") && strings.Contains("DEMO-C") && !strings.Contains("DEMO-B") && !strings.Contains("hidden-A"));
            Check(strings.Contains("=1+1") && !sheet.Contains("<f>") && sheet.Contains("150.75") && !view.OptionsPrint.AutoWidth);
        });
        Test("PDF oluşturulur ve yazdırma ayarı geri yüklenir", () =>
        {
            var file = Path.Combine(folder, "filtered.pdf"); GridExportService.Export(grid, "Parça Kataloğu", "Melike Otomotiv", file, true);
            Check(File.ReadAllText(file)[..4] == "%PDF" && new FileInfo(file).Length > 1000 && !view.OptionsPrint.AutoWidth);
        });
        Test("Yanlış uzantı mevcut dosyayı bozmaz", () =>
        {
            var path = Path.Combine(folder, "protected.db"); File.WriteAllText(path, "unchanged");
            try { GridExportService.Export(grid, "Parçalar", "MTK-GOS", path, false); throw new InvalidOperationException("Ret bekleniyordu."); }
            catch (ArgumentException) { }
            Check(File.ReadAllText(path) == "unchanged");
        });
        Test("Boş filtre mevcut çıktının üzerine yazmaz", () =>
        {
            view.ActiveFilterString = "[Stock] > 999";
            var path = Path.Combine(folder, "unchanged.xlsx"); File.WriteAllText(path, "unchanged");
            try { GridExportService.Export(grid, "Parçalar", "MTK-GOS", path, false); throw new InvalidOperationException("Ret bekleniyordu."); }
            catch (ArgumentException) { }
            Check(File.ReadAllText(path) == "unchanged");
        });
        File.WriteAllText(Path.Combine(folder, "result.json"), JsonSerializer.Serialize(new { passed, failed, folder }));
        Console.WriteLine($"{passed}/{passed + failed} Windows görünüm/dışa aktarma senaryosu başarılı. Çıktı: {folder}");
        return failed == 0 ? 0 : 1;
    }

    public sealed record TestRow(string Id, string Code, string Name, int Stock, decimal Price);
}
