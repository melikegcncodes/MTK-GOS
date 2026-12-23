using System.Runtime.InteropServices;
using DevExpress.Skins;
using DevExpress.Skins.XtraForm;
using DevExpress.Utils;
using DevExpress.Utils.Drawing;
using DevExpress.XtraEditors;

namespace MTKGOS.WinForms.Accounts;

// Keep the standard DevExpress window controls and hit testing; color only
// the caption to match the account screens' navy panel surfaces.
internal class AccountWindowForm : XtraForm
{
    protected override FormPainter CreateFormBorderPainter() => new AccountFormPainter(this, LookAndFeel);

    private sealed class AccountFormPainter(AccountWindowForm form, ISkinProvider provider) : FormPainter(form, provider)
    {
        protected override void DrawBackground(GraphicsCache cache)
        {
            base.DrawBackground(cache);
            if (!SystemInformation.HighContrast) cache.FillRectangle(AccountFormStyle.Surface, CaptionBounds);
        }
        protected override void DrawText(GraphicsCache cache)
        {
            if (SystemInformation.HighContrast) { base.DrawText(cache); return; }
            if (string.IsNullOrEmpty(Text) || TextBounds.IsEmpty) return;
            using var appearance = new AppearanceObject(GetDefaultAppearance());
            appearance.ForeColor = AccountFormStyle.Foreground;
            appearance.TextOptions.VAlignment = VertAlignment.Center;
            appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
            cache.DrawString(Text, appearance.Font, appearance.GetForeBrush(cache), TextBounds, appearance.GetStringFormat());
        }
    }
    [DllImport("user32.dll")]
    private static extern bool RedrawWindow(IntPtr window, IntPtr rectangle, IntPtr region, uint flags);
    private void RefreshCaption()
    {
        if (IsHandleCreated) _ = RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, 0x501);
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); RefreshCaption(); }
    protected override void OnSystemColorsChanged(EventArgs e) { base.OnSystemColorsChanged(e); RefreshCaption(); }
}
