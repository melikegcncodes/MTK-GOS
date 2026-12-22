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
        _pdfButton.Click += (_, _) => ExportPdfReport();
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
                var titleHeight = title.Font.Height + gap;
                title.Bounds = new Rectangle(title.Left, Math.Max(0, (header.ClientSize.Height - titleHeight) / 2),
                    Math.Max(1, header.ClientSize.Width - _themeActions.Width - title.Left - gap), titleHeight);
            }
        }
        finally { _arrangingTheme = false; }
    }

    private void ApplyTheme(AppAppearance settings)
    {
        _appearance = settings;
        var dark = settings.Theme == AppTheme.Dark;
        UserLookAndFeel.Default.SetSkinStyle(settings.Theme switch
        { AppTheme.Dark => "Office 2019 Black", AppTheme.Blue => "Office 2016 Colorful", _ => "Office 2019 Colorful" });
        foreach (var control in Descendants(this))
        {
            if (control is LabelControl label) label.Appearance.Options.UseForeColor = false;
            if (control is PanelControl panel) panel.Appearance.Options.UseBackColor = false;
        }
        var background = dark ? Color.FromArgb(27, 32, 39) : settings.Theme == AppTheme.Blue ? Color.FromArgb(235, 242, 251) : Color.FromArgb(245, 247, 250);
        var sidebar = dark ? Color.FromArgb(35, 41, 50) : settings.Theme == AppTheme.Blue ? Color.FromArgb(222, 233, 248) : Color.FromArgb(235, 240, 246);
        var card = dark ? Color.FromArgb(43, 51, 63) : Color.White;
        var foreground = dark ? Color.FromArgb(232, 238, 246) : Color.FromArgb(28, 42, 60);
        var accent = dark ? Color.FromArgb(96, 165, 250) : Color.FromArgb(37, 99, 235);
        void PaintPanel(string name, Color color)
        {
            if (FindControl<PanelControl>(name) is { } panel)
            { panel.Appearance.BackColor = color; panel.Appearance.Options.UseBackColor = true; }
        }
        Appearance.BackColor = background; Appearance.Options.UseBackColor = true;
        foreach (var name in new[] { "pnlHeader", "pnlContent", "pnlThemeActions" }) PaintPanel(name, background);
        PaintPanel("pnlNavigation", sidebar);
        foreach (var name in new[] { "pnlPartsMetric", "pnlCriticalMetric", "pnlSalesMetric", "pnlMovementMetric" }) PaintPanel(name, card);
        foreach (var name in new[] { "lblBrand", "lblTagline", "lblPageTitle", "labelControl1", "lblCriticalCaption", "lblSalesCaption", "lblMovementCaption" })
            if (FindControl<LabelControl>(name) is { } label)
            { label.Appearance.ForeColor = foreground; label.Appearance.Options.UseForeColor = true; }
        foreach (var name in new[] { "lblPartsValue", "lblCriticalValue", "lblSalesValue", "lblMovementValue" })
            if (FindControl<LabelControl>(name) is { } value)
            { value.Appearance.ForeColor = accent; value.Appearance.Options.UseForeColor = true; }
        Text = "MTK-GOS · Araç Yedek Parça Yönetimi";
        SetLabel("lblBrand", "MTK-GOS"); SetLabel("lblTagline", "YEDEK PARÇA YÖNETİMİ");
        if (_themeButton is { } button)
        {
            button.ButtonStyle = BorderStyles.Simple;
            button.Appearance.BackColor = Color.FromArgb(37, 99, 235); button.Appearance.ForeColor = Color.White;
            button.Appearance.Options.UseBackColor = button.Appearance.Options.UseForeColor = true;
        }
        LayoutThemeActions();
    }

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        { yield return child; foreach (var nested in Descendants(child)) yield return nested; }
    }
}
