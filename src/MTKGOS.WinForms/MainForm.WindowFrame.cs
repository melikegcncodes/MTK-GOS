using System.Runtime.InteropServices;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    // Windows başlığı korunur: sürükleme, Snap ve sistem düğmeleri Windows tarafından yönetilir.
    private const int DwmDarkMode = 20, DwmBorderColor = 34, DwmCaptionColor = 35, DwmTextColor = 36;

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private void ApplyWindowFrame()
    {
        // Özel başlık renkleri Windows 11'den itibaren desteklenir. Eski sistemlerde doğal başlık kalır.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) || !IsHandleCreated || _uiColors is not { } p) return;
        var caption = SystemInformation.HighContrast ? -1 : ColorTranslator.ToWin32(p.Sidebar);
        var text = SystemInformation.HighContrast ? -1 : ColorTranslator.ToWin32(p.Text);
        var border = SystemInformation.HighContrast ? -1 : ColorTranslator.ToWin32(p.Border);
        var dark = !SystemInformation.HighContrast && p.Dark ? 1 : 0;
        _ = DwmSetWindowAttribute(Handle, DwmDarkMode, ref dark, sizeof(int));
        _ = DwmSetWindowAttribute(Handle, DwmCaptionColor, ref caption, sizeof(int));
        _ = DwmSetWindowAttribute(Handle, DwmTextColor, ref text, sizeof(int));
        _ = DwmSetWindowAttribute(Handle, DwmBorderColor, ref border, sizeof(int));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyWindowFrame();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        ApplyWindowFrame();
    }

    protected override void OnSystemColorsChanged(EventArgs e)
    {
        base.OnSystemColorsChanged(e);
        ApplyWindowFrame();
    }
}
