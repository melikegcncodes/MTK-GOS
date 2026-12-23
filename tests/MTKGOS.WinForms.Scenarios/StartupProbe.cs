using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using DevExpress.XtraEditors;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms;

internal static class StartupProbe
{
    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "probe-" + Guid.NewGuid().ToString("N") + ".db");
        var administrator = AccountTestData.Administrator(path);
        var clock = Stopwatch.StartNew();
        double previous = 0, gap = 0;
        using var timer = new System.Windows.Forms.Timer { Interval = 15 };
        timer.Tick += (_, _) => { var now = clock.Elapsed.TotalMilliseconds; gap = Math.Max(gap, now - previous); previous = now; };
        timer.Start();
        using var form = new MainForm(new AppearanceStore(Path.Combine(folder, "preferences")), path, administrator);
        form.Show();
        bool Busy() => (bool)typeof(MainForm).GetField("_catalogBusy", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(form)!;
        bool Ready() => (bool)typeof(MainForm).GetField("_catalogReady", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(form)!;
        void Pump(Func<bool> done)
        {
            var until = DateTime.UtcNow.AddSeconds(30);
            do { System.Windows.Forms.Application.DoEvents(); Thread.Sleep(1); if (DateTime.UtcNow > until) throw new TimeoutException("Sayfa yüklenemedi."); } while (!done());
            System.Windows.Forms.Application.DoEvents();
        }
        Pump(() => Ready() && !Busy());
        var startupMs = clock.Elapsed.TotalMilliseconds;
        var startupGapMs = Math.Max(gap, clock.Elapsed.TotalMilliseconds - previous);
        var pages = new List<object>();
        foreach (var round in new[] { 1, 2 })
            foreach (var buttonName in new[] { "btnParts", "btnCompatibility", "btnStockMovements", "btnSales", "btnCustomers", "btnSuppliers", "btnAiAssistant", "btnDashboard" })
            {
                previous = clock.Elapsed.TotalMilliseconds; gap = 0;
                var start = clock.Elapsed.TotalMilliseconds;
                form.Controls.Find(buttonName, true).OfType<SimpleButton>().Single().PerformClick();
                var clickMs = clock.Elapsed.TotalMilliseconds - start;
                Pump(() => !Busy());
                var elapsedMs = clock.Elapsed.TotalMilliseconds - start;
                pages.Add(new { round, buttonName, clickMs, elapsedMs, maxUiGapMs = Math.Max(gap, clock.Elapsed.TotalMilliseconds - previous) });
            }
        form.Close();
        var result = new { architecture = RuntimeInformation.ProcessArchitecture.ToString(), startupMs, startupGapMs, pages };
        File.WriteAllText(Path.Combine(folder, "performance.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(JsonSerializer.Serialize(result));
        return 0;
    }
}
