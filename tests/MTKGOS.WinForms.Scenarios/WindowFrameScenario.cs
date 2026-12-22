using System.Runtime.InteropServices;
using DevExpress.XtraEditors;
using MTKGOS.Application.Appearance;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms;

internal static class WindowFrameScenario
{
    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);

    private sealed class FrameForm(AppearanceStore store) : MainForm(store)
    {
        internal void RebuildHandle() => RecreateHandle();
    }

    internal static void Run(AppearanceStore store)
    {
        foreach (var theme in new[] { AppTheme.Light, AppTheme.Dark, AppTheme.Blue })
        {
            store.Save(new AppAppearance { Theme = theme });
            using var form = new FrameForm(store);
            form.SetupUserFeatures();
            var sidebar = form.Controls.Find("pnlNavigation", true).OfType<PanelControl>().Single();
            void CheckFrame()
            {
                _ = form.Handle;
                if (form.FormBorderStyle != FormBorderStyle.Sizable || !form.ControlBox || !form.MinimizeBox || !form.MaximizeBox)
                    throw new InvalidOperationException("Doğal pencere işlemleri korunmadı.");
                if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) || SystemInformation.HighContrast) return;
                var result = DwmGetWindowAttribute(form.Handle, 35, out var actual, sizeof(int));
                if (result != 0 || actual != ColorTranslator.ToWin32(sidebar.Appearance.BackColor))
                    throw new InvalidOperationException("Windows başlığı tema rengiyle eşleşmiyor.");
                result = DwmGetWindowAttribute(form.Handle, 36, out actual, sizeof(int));
                if (result != 0 || actual != ColorTranslator.ToWin32(sidebar.Appearance.ForeColor))
                    throw new InvalidOperationException("Windows başlık metni okunabilir tema rengini kullanmıyor.");
            }
            CheckFrame();
            form.RebuildHandle(); CheckFrame();
        }
    }
}
