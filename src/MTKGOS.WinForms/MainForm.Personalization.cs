using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MTKGOS.Application.Appearance;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms.Appearance;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private readonly AppearanceStore _appearanceStore;
    private AppAppearance _appearance = new();
    private SimpleButton? _themeButton;
    private PanelControl? _themeActions;
    private bool _userFeaturesReady, _arrangingTheme;

    private void InitializeUserFeatures() => Shown += (_, _) => SetupUserFeatures();

    internal void SetupUserFeatures()
    {
        if (_userFeaturesReady) return;
        _userFeaturesReady = true;
        if (FindControl<PanelControl>("pnlHeader") is not { } header) return;
        _themeActions = new PanelControl { Name = "pnlThemeActions", Dock = DockStyle.Right, BorderStyle = BorderStyles.NoBorder };
        _themeButton = new SimpleButton { Name = "btnTheme", Text = "Tema" };
        _pdfButton = new SimpleButton { Name = "btnExportPdf", Text = "PDF" };
        _pdfButton.Click += async (_, _) => await ExportPdfReportAsync();
        _themeActions.Controls.Add(_pdfButton);
        _themeActions.Controls.Add(_themeButton);
        header.Controls.Add(_themeActions); _themeActions.BringToFront();
        // Ölçüler her yerleşimde gerçek istemci alanından hesaplanır. DPI ikinci kez çarpılmaz.
        header.Layout += (_, _) => LayoutThemeActions();
        _themeActions.SizeChanged += (_, _) => LayoutThemeActions();
        _themeButton.FontChanged += (_, _) => LayoutThemeActions();
        _themeButton.Click += (_, _) =>
        {
            using var dialog = new AppearanceDialog(_appearance, _appearanceStore);
            if (dialog.ShowDialog(this) == DialogResult.OK && dialog.SavedSettings is { } saved) ApplyTheme(saved);
        };
        var loaded = _appearanceStore.Load();
        ApplyTheme(loaded.Settings);
        if (loaded.Warning is not null) XtraMessageBox.Show(this, loaded.Warning, "Tema", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    internal void LayoutThemeActions()
    {
        if (_arrangingTheme || _themeButton is null || _themeActions?.Parent is not Control header) return;
        _arrangingTheme = true;
        try
        {
            var gap = Math.Max(6, _themeButton.Font.Height / 2);
            var height = Math.Max(1, Math.Min(header.ClientSize.Height - 2 * gap, _themeButton.Font.Height * 2));
            var width = Math.Max(80, TextRenderer.MeasureText(_themeButton.Text, _themeButton.Font).Width + 4 * gap);
            _themeActions.Width = 2 * width + 3 * gap;
            var top = Math.Max(0, (header.ClientSize.Height - height) / 2);
            if (_pdfButton is not null) _pdfButton.Bounds = new Rectangle(gap, top, width, height);
            _themeButton.Bounds = new Rectangle(width + 2 * gap, top, width, height);
            if (FindControl<LabelControl>("lblPageTitle") is { } title)
            {
                title.AutoSizeMode = LabelAutoSizeMode.None; title.AutoEllipsis = true;
                var titleHeight = title.Appearance.Font.Height + gap;
                title.Bounds = new Rectangle(title.Left, Math.Max(0, (header.ClientSize.Height - titleHeight) / 2),
                    Math.Max(1, header.ClientSize.Width - _themeActions.Width - title.Left - gap), titleHeight);
            }
        }
        finally { _arrangingTheme = false; }
    }

    private void ApplyTheme(AppAppearance settings)
    {
        _appearance = settings;
        ApplyReferenceStyle(settings);
        Text = "MTK-GOS · Araç Yedek Parça Yönetimi";
        SetLabel("lblBrand", "MTK-GOS"); SetLabel("lblTagline", "YEDEK PARÇA YÖNETİMİ");
        LayoutThemeActions();
    }

    private void AlignToolbarAction(SimpleButton button, SimpleButton reference)
    {
        var parent = reference.Parent!;
        button.Dock = DockStyle.None;
        button.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        var arranging = false;
        void Arrange()
        {
            if (arranging || parent.IsDisposed || button.IsDisposed) return;
            arranging = true;
            try
            {
                var gap = Math.Max(8, (int)(8 * DeviceDpi / 96f));
                button.Bounds = new Rectangle(Math.Max(0, parent.ClientSize.Width - reference.Width - gap),
                    reference.Top, reference.Width, reference.Height);
            }
            finally { arranging = false; }
        }
        parent.Layout += (_, _) => Arrange();
        reference.SizeChanged += (_, _) => Arrange();
        reference.LocationChanged += (_, _) => Arrange();
        Arrange();
    }

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        { yield return child; foreach (var nested in Descendants(child)) yield return nested; }
    }
}
