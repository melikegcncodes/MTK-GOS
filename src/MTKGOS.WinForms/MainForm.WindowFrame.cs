using System.Runtime.InteropServices;
using DevExpress.Skins;
using DevExpress.Skins.XtraForm;
using DevExpress.Utils;
using DevExpress.Utils.Drawing;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    // XtraForm başlığı skin tarafından çizilir. Yalnız arka plan ve yazı özelleştirilir;
    // sistem düğmeleri, hit-test, sürükleme ve boyutlandırma DevExpress/Windows'ta kalır.
    protected override FormPainter CreateFormBorderPainter() => new ThemeFormPainter(this, LookAndFeel);

    private sealed class ThemeFormPainter(MainForm form, ISkinProvider provider) : FormPainter(form, provider)
    {
        protected override void DrawBackground(GraphicsCache cache)
        {
            base.DrawBackground(cache);
            if (!SystemInformation.HighContrast && form._uiColors is { } p)
                cache.FillRectangle(p.Sidebar, CaptionBounds);
        }

        protected override void DrawText(GraphicsCache cache)
        {
            if (SystemInformation.HighContrast || form._uiColors is not { } p)
            { base.DrawText(cache); return; }
            if (string.IsNullOrEmpty(Text) || TextBounds.IsEmpty) return;
            using var appearance = new AppearanceObject(GetDefaultAppearance());
            appearance.ForeColor = p.Text;
            appearance.Font = form.UiFont(9.5f);
            appearance.TextOptions.VAlignment = VertAlignment.Center;
            appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
            cache.DrawString(Text, appearance.Font, appearance.GetForeBrush(cache), TextBounds, appearance.GetStringFormat());
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RedrawWindow(IntPtr window, IntPtr rectangle, IntPtr region, uint flags);

    private void ApplyWindowFrame()
    {
        if (!IsHandleCreated) return;
        // RDW_INVALIDATE | RDW_UPDATENOW | RDW_FRAME: istemci dışındaki başlık da yenilenir.
        _ = RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, 0x501);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyWindowFrame();
    }

    protected override void OnSystemColorsChanged(EventArgs e)
    {
        base.OnSystemColorsChanged(e);
        ApplyWindowFrame();
    }
}
