using System.Runtime.InteropServices;
using DevExpress.XtraEditors;
using MTKGOS.Application.Appearance;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms;

internal static class WindowFrameScenario
{
    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr window, IntPtr context, uint flags);

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmFlush();

    private sealed class FrameForm(AppearanceStore store) : MainForm(store)
    {
        // Shown içindeki üretim veri yüklemesi bu görsel testte çalıştırılmaz.
        protected override void OnShown(EventArgs e) => SetupUserFeatures();
        internal void RebuildHandle() => RecreateHandle();
    }

    internal static void Run(AppearanceStore store)
    {
        foreach (var theme in new[] { AppTheme.Light, AppTheme.Dark, AppTheme.Blue })
        {
            store.Save(new AppAppearance { Theme = theme });
            using var form = new FrameForm(store);
            form.SetupUserFeatures();
            form.Show();
            var sidebar = form.Controls.Find("pnlNavigation", true).OfType<PanelControl>().Single();
            void CheckFrame()
            {
                _ = form.Handle;
                if (form.FormBorderStyle != FormBorderStyle.Sizable || !form.ControlBox || !form.MinimizeBox || !form.MaximizeBox)
                    throw new InvalidOperationException("Doğal pencere işlemleri korunmadı.");
                if (SystemInformation.HighContrast) return;
                System.Windows.Forms.Application.DoEvents();
                _ = DwmFlush();
                using var image = new Bitmap(form.Width, form.Height);
                using (var graphics = Graphics.FromImage(image))
                {
                    var context = graphics.GetHdc();
                    try { if (!PrintWindow(form.Handle, context, 2)) throw new InvalidOperationException("Başlık çizdirilemedi."); }
                    finally { graphics.ReleaseHdc(context); }
                }
                var y = Math.Max(2, (form.Height - form.ClientSize.Height) / 3);
                var actual = image.GetPixel(form.Width / 2, y);
                var expected = sidebar.Appearance.BackColor;
                if (Math.Abs(actual.R - expected.R) > 2 || Math.Abs(actual.G - expected.G) > 2 || Math.Abs(actual.B - expected.B) > 2)
                    throw new InvalidOperationException($"Windows başlık çizimi tema rengiyle eşleşmiyor: {actual} / {expected}.");
            }
            CheckFrame();
            form.RebuildHandle(); CheckFrame();
            form.ShowDataPage(form.Controls.Find("pnlContacts", true).OfType<PanelControl>().Single(), "Müşteriler");
            System.Windows.Forms.Application.DoEvents();
            foreach (var name in new[] { "txtContactName", "searchContacts" })
            {
                var edit = form.Controls.Find(name, true).OfType<TextEdit>().Single();
                using var graphics = edit.CreateGraphics();
                if (edit.Height < Math.Ceiling(edit.Properties.Appearance.Font.GetHeight(graphics)) + 4 || edit.Bottom > edit.Parent!.ClientSize.Height)
                    throw new InvalidOperationException("Tek satırlı editör yazısı kesiliyor: " + name);
            }
        }
    }
}
