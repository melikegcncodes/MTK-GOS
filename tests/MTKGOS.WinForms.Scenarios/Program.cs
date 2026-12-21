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
    private static int Main()
    {
        System.Windows.Forms.Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        System.Windows.Forms.Application.EnableVisualStyles();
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
        Test("Üç temada kartlar belirgin, üst düğme farklı ölçeklerde kesilmez ve kaldırılan araçlar yoktur", () =>
        {
            foreach (var pair in new[] { (AppTheme.Light, "Office 2019 Colorful"), (AppTheme.Dark, "Office 2019 Black"), (AppTheme.Blue, "Office 2016 Colorful") })
            {
                store.Save(new AppAppearance { Theme = pair.Item1 });
                using var form = new MainForm(store); form.SetupUserFeatures();
                Check(UserLookAndFeel.Default.ActiveSkinName == pair.Item2 && form.Text.StartsWith("MTK-GOS"));
                var header = form.Controls.Find("pnlHeader", true).OfType<PanelControl>().Single();
                var button = form.Controls.Find("btnTheme", true).OfType<SimpleButton>().Single();
                var card = form.Controls.Find("pnlPartsMetric", true).OfType<PanelControl>().Single();
                var content = form.Controls.Find("pnlContent", true).OfType<PanelControl>().Single();
                Check(card.Appearance.Options.UseBackColor && card.Appearance.BackColor.ToArgb() != content.Appearance.BackColor.ToArgb());
                Check(form.Controls.Find("btnExportExcel", true).Length == 0 && form.Controls.Find("btnExportPdf", true).Length == 0 && form.Controls.Find("picApplicationLogo", true).Length == 0);
                void CheckLayout()
                {
                    form.LayoutThemeActions();
                    Check(button.Height > button.Font.Height && button.Top >= 0 && button.Bottom <= header.ClientSize.Height);
                    Check(button.Left >= 0 && button.Right <= button.Parent!.ClientSize.Width);
                }
                CheckLayout(); form.Scale(new SizeF(2, 2)); form.PerformLayout(); CheckLayout();
                form.Scale(new SizeF(.75f, .75f)); form.PerformLayout(); CheckLayout();
                using var dialog = new AppearanceDialog(store.Load().Settings, store);
                Check(dialog.Controls.OfType<ComboBoxEdit>().Single().Properties.Items.Count == 3);
                Check(!dialog.Controls.OfType<PictureEdit>().Any() && !dialog.Controls.OfType<ColorPickEdit>().Any());
            }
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
        File.WriteAllText(Path.Combine(folder, "result.json"), JsonSerializer.Serialize(new { passed, failed, folder }));
        Console.WriteLine($"{passed}/{passed + failed} Windows tema senaryosu başarılı. Çıktı: {folder}");
        return failed == 0 ? 0 : 1;
    }
}
