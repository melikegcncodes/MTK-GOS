using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Appearance;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private sealed record UiColors(Color Background, Color Sidebar, Color Surface, Color Raised,
        Color Border, Color Text, Color Muted, Color Accent, Color Success, Color Danger, bool Dark);
    private UiColors? _uiColors;
    private readonly Dictionary<(float, FontStyle), Font> _uiFonts = [];
    private readonly Dictionary<(string, int), SvgImage> _uiIcons = [];
    private bool _referenceStyleReady;
    private string _selectedNavigation = "btnDashboard";

    private Font UiFont(float size, FontStyle style = FontStyle.Regular)
    {
        var key = (size, style);
        if (!_uiFonts.TryGetValue(key, out var font)) _uiFonts[key] = font = new Font("Segoe UI", size, style);
        return font;
    }

    private void ApplyReferenceStyle(AppAppearance settings)
    {
        Color Hex(string value) => ColorTranslator.FromHtml(value);
        var light = settings.Theme == AppTheme.Light;
        var blue = settings.Theme == AppTheme.Blue;
        var p = _uiColors = light
            ? new(Hex("#F1F5FB"), Hex("#E3EAF6"), Color.White, Hex("#F3F6FC"), Hex("#C9D5E9"), Hex("#14243E"), Hex("#526581"), Hex("#2563EB"), Hex("#13885B"), Hex("#C23C50"), false)
            : new(Hex(blue ? "#0F1B32" : "#0B1224"), Hex(blue ? "#1B2D4D" : "#14213B"), Hex("#121E34"), Hex("#202E48"), Hex("#354967"), Hex("#E8EFFC"), Hex("#AABAD4"), Hex("#2779F5"), Hex("#21BE82"), Hex("#F58D9D"), true);
        UserLookAndFeel.Default.SetSkinStyle(light ? "Office 2019 Colorful" : "Office 2019 Black");
        if (!_referenceStyleReady)
        {
            _referenceStyleReady = true;
            foreach (var panel in Descendants(this).OfType<PanelControl>()) panel.Paint += PaintReferencePanel;
            foreach (var edit in Descendants(this).OfType<TextEdit>().Where(x => x is not MemoEdit))
            {
                edit.HandleCreated += (_, _) => EnsureSingleLineHeight(edit);
                edit.SizeChanged += (_, _) => EnsureSingleLineHeight(edit);
            }
            if (FindControl<PanelControl>("pnlNavigation") is { } navigation)
            {
                var footer = new LabelControl { Name = "lblApplicationFooter", Dock = DockStyle.Bottom,
                    Height = Math.Max(62, navigation.Height / 13), AutoSizeMode = LabelAutoSizeMode.None,
                    Text = "MTK-GOS  ·  v" + typeof(MainForm).Assembly.GetName().Version!.ToString(3) + "\nYedek Parça Yönetimi", Padding = new Padding(16, 8, 8, 8) };
                navigation.Controls.Add(footer);
            }
            if (FindControl<PanelControl>("pnlSalesLists") is { } salesLists)
            {
                var caption = new LabelControl { Name = "lblSaleCartTitle", Text = "Satış İşlemleri", Dock = DockStyle.Top,
                    Height = (int)(34 * DeviceDpi / 96f), AutoSizeMode = LabelAutoSizeMode.None };
                salesLists.Controls.Add(caption);
            }
            Disposed += (_, _) => { foreach (var font in _uiFonts.Values) font.Dispose(); };
        }
        Appearance.BackColor = p.Background; Appearance.Options.UseBackColor = true;
        foreach (var panel in Descendants(this).OfType<PanelControl>())
        {
            var surface = panel.Name.EndsWith("Editor") || panel.Name.EndsWith("Metric") || panel.Name is "pnlSaleHistory" or "pnlSalesLists";
            var color = panel.Name == "pnlNavigation" ? p.Sidebar : surface ? p.Surface : p.Background;
            PaintAppearance(panel.Appearance, color, p.Text, p.Border);
            if (panel.Name is "pnlSaleHistory" or "pnlSalesLists") panel.Padding = new Padding((int)(7 * DeviceDpi / 96f));
            panel.Invalidate();
        }
        foreach (var label in Descendants(this).OfType<LabelControl>())
        {
            label.Appearance.Font = UiFont(9.5f);
            label.Appearance.ForeColor = p.Text;
            label.Appearance.Options.UseFont = label.Appearance.Options.UseForeColor = true;
            if (label.Name.EndsWith("Caption") || label.Name == "lblTagline" || label.Name == "lblApplicationFooter") label.Appearance.ForeColor = p.Muted;
            if (label.Name.EndsWith("Title")) label.Appearance.Font = UiFont(11, FontStyle.Bold);
            if (label.Name is "lblPartsValue" or "lblCriticalValue" or "lblSalesValue" or "lblMovementValue")
            { label.Appearance.Font = UiFont(24, FontStyle.Bold); label.Appearance.ForeColor = p.Dark ? Color.FromArgb(217, 232, 255) : p.Accent; }
        }
        if (FindControl<LabelControl>("lblBrand") is { } brand)
        { brand.Appearance.Font = UiFont(18, FontStyle.Bold); SetLabelIcon(brand, "car", p.Dark ? Color.FromArgb(122, 190, 255) : p.Accent); }
        if (FindControl<LabelControl>("lblPageTitle") is { } title) title.Appearance.Font = UiFont(19, FontStyle.Bold);
        foreach (var edit in Descendants(this).OfType<BaseEdit>())
        {
            edit.Properties.BorderStyle = BorderStyles.Simple;
            PaintAppearance(edit.Properties.Appearance, p.Raised, p.Text, p.Border);
            edit.Properties.Appearance.Font = UiFont(9.5f); edit.Properties.Appearance.Options.UseFont = true;
            PaintAppearance(edit.Properties.AppearanceFocused, p.Raised, p.Text, p.Accent);
            PaintAppearance(edit.Properties.AppearanceDisabled, p.Surface, p.Muted, p.Border);
            if (edit is SearchControl search) search.Properties.NullValuePrompt = "Aramak için yazınız…";
            if (edit is TextEdit text && text is not MemoEdit) EnsureSingleLineHeight(text);
        }
        foreach (var button in Descendants(this).OfType<SimpleButton>()) StyleActionButton(button);
        foreach (var grid in Descendants(this).OfType<GridControl>())
            if (grid.MainView is GridView view) StyleGrid(view);
        foreach (var name in new[] { "lblSaleEditorTitle", "lblSaleHistoryTitle", "lblSaleTotalCaption", "lblSaleCartTitle" })
            if (FindControl<LabelControl>(name) is { } label) SetLabelIcon(label, name == "lblSaleHistoryTitle" ? "check" : "cart", p.Text);
        if (FindControl<LabelControl>("lblSaleTotalValue") is { } total)
        { total.Appearance.Font = UiFont(17, FontStyle.Bold); total.Appearance.ForeColor = p.Success; }
        if (FindControl<LabelControl>("lblSaleUnitPriceValue") is { } price)
        { PaintAppearance(price.Appearance, p.Raised, p.Muted, p.Border); price.Padding = new Padding(8, 0, 8, 0); }
        UpdateSidebarStyle();
        ApplyWindowFrame();
        LayoutThemeActions();
    }

    private static void PaintAppearance(AppearanceObject a, Color background, Color foreground, Color border)
    {
        a.BackColor = background; a.ForeColor = foreground; a.BorderColor = border;
        a.Options.UseBackColor = a.Options.UseForeColor = a.Options.UseBorderColor = true;
    }

    private static Color Mix(Color first, Color second, float amount) => Color.FromArgb(
        (int)(first.R * (1 - amount) + second.R * amount),
        (int)(first.G * (1 - amount) + second.G * amount),
        (int)(first.B * (1 - amount) + second.B * amount));

    private void EnsureSingleLineHeight(TextEdit edit)
    {
        if (!edit.IsHandleCreated || edit.IsDisposed || edit.Properties.AutoHeight) return;
        using var graphics = edit.CreateGraphics();
        var minimum = (int)Math.Ceiling(edit.Properties.Appearance.Font.GetHeight(graphics)) + (int)(6 * DeviceDpi / 96f);
        if (edit.Height < minimum) edit.Height = minimum;
    }

    private void StyleActionButton(SimpleButton button)
    {
        if (_uiColors is not { } p) return;
        var success = button.Name == "btnCompleteSale";
        var primary = success || button.Name is "btnAddToCart" or "btnSavePart" or "btnSaveContact" or "btnSaveCompatibility" or "btnSaveVehicle" or "btnReceiveStock" or "btnAskAi";
        var danger = button.Name.Contains("Delete") || button.Name is "btnRemoveCartLine" or "btnIssueStock" or "btnCancelSale";
        var bg = primary ? success ? Color.FromArgb(19, 139, 92) : p.Accent : p.Raised;
        var fg = primary ? Color.White : danger ? p.Danger : p.Text;
        button.ButtonStyle = BorderStyles.Simple;
        button.Appearance.Font = UiFont(9.5f, primary ? FontStyle.Bold : FontStyle.Regular);
        button.Appearance.Options.UseFont = true;
        PaintAppearance(button.Appearance, bg, fg, primary ? Mix(bg, Color.White, .28f) : p.Border);
        button.Appearance.BackColor2 = Mix(bg, p.Dark || primary ? Color.Black : Color.White, .12f);
        button.Appearance.GradientMode = LinearGradientMode.Vertical;
        PaintAppearance(button.AppearanceHovered, Mix(bg, Color.White, .10f), fg, p.Accent);
        PaintAppearance(button.AppearancePressed, Mix(bg, Color.Black, .12f), fg, p.Accent);
        PaintAppearance(button.AppearanceDisabled, p.Surface, p.Muted, p.Border);
        var icon = button.Name switch
        {
            "btnTheme" => "settings", "btnExportPdf" or "btnViewSale" => "file", "btnCompleteSale" => "check",
            "btnAddToCart" => "plus", "btnRemoveCartLine" => "trash", "btnClearCart" => "clear",
            "btnAskAi" => "bot", "btnCancelAi" or "btnCancelSale" => "clear", _ => button.Name.Contains("Refresh") || button.Name.Contains("Reset") ? "refresh"
                : button.Name.Contains("Delete") ? "trash" : button.Name.Contains("Save") ? "save" : button.Name.Contains("New") ? "plus" : "box"
        };
        SetButtonIcon(button, icon, fg);
    }

    private void StyleGrid(GridView view)
    {
        var p = _uiColors!;
        ConfigureStockStatus(view);
        view.PaintStyleName = "Flat";
        view.BorderStyle = BorderStyles.Simple;
        PaintAppearance(view.Appearance.Empty, p.Surface, p.Text, p.Border);
        PaintAppearance(view.Appearance.Row, p.Surface, p.Text, p.Border);
        PaintAppearance(view.Appearance.EvenRow, p.Raised, p.Text, p.Border);
        PaintAppearance(view.Appearance.HeaderPanel, p.Raised, p.Text, p.Border);
        view.Appearance.Row.Font = UiFont(9.5f); view.Appearance.Row.Options.UseFont = true;
        view.Appearance.HeaderPanel.Font = UiFont(9.5f, FontStyle.Bold); view.Appearance.HeaderPanel.Options.UseFont = true;
        PaintAppearance(view.Appearance.FocusedRow, Color.FromArgb(35, 79, 163), Color.White, p.Accent);
        PaintAppearance(view.Appearance.SelectedRow, Color.FromArgb(35, 79, 163), Color.White, p.Accent);
        PaintAppearance(view.Appearance.HideSelectionRow, Color.FromArgb(35, 79, 163), Color.White, p.Accent);
        PaintAppearance(view.Appearance.HorzLine, p.Border, p.Text, p.Border);
        PaintAppearance(view.Appearance.VertLine, p.Border, p.Text, p.Border);
        PaintAppearance(view.Appearance.FilterPanel, p.Raised, p.Text, p.Border);
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        var scale = DeviceDpi / 96f;
        view.RowHeight = (int)(28 * scale); view.ColumnPanelRowHeight = (int)(31 * scale);
    }

    private void UpdateNavigationSelection(PanelControl? page, string title)
    {
        _selectedNavigation = page?.Name switch
        {
            "pnlCatalog" => "btnParts", "pnlStock" => "btnStockMovements", "pnlSales" => "btnSales",
            "pnlCompatibility" => "btnCompatibility", "pnlAiAssistant" => "btnAiAssistant",
            "pnlContacts" => title == "Tedarikçiler" ? "btnSuppliers" : "btnCustomers", _ => "btnDashboard"
        };
        UpdateSidebarStyle();
    }

    private void UpdateSidebarStyle()
    {
        if (_uiColors is not { } p) return;
        var icons = new Dictionary<string, string> { ["btnDashboard"] = "home", ["btnParts"] = "box", ["btnCompatibility"] = "car", ["btnStockMovements"] = "arrows", ["btnSales"] = "cart", ["btnCustomers"] = "users", ["btnSuppliers"] = "truck", ["btnAiAssistant"] = "bot" };
        foreach (var (name, icon) in icons)
            if (FindControl<SimpleButton>(name) is { } button)
            {
                var selected = name == _selectedNavigation;
                var bg = selected ? p.Accent : p.Sidebar;
                var fg = selected ? Color.White : p.Text;
                button.ButtonStyle = selected ? BorderStyles.Simple : BorderStyles.NoBorder;
                button.Text = button.Text.Trim();
                PaintAppearance(button.Appearance, bg, fg, selected ? Mix(p.Accent, Color.White, .28f) : p.Sidebar);
                button.Appearance.BackColor2 = selected ? Color.FromArgb(28, 65, 164) : p.Sidebar;
                button.Appearance.Font = UiFont(10, selected ? FontStyle.Bold : FontStyle.Regular);
                button.Appearance.Options.UseFont = true;
                button.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
                button.Appearance.Options.UseTextOptions = true;
                PaintAppearance(button.AppearanceHovered, p.Raised, p.Text, p.Border);
                PaintAppearance(button.AppearancePressed, p.Accent, Color.White, p.Accent);
                button.Padding = new Padding(Math.Max(8, button.Height / 5), 0, 6, 0);
                SetButtonIcon(button, icon, fg);
            }
        if (FindControl<LabelControl>("lblPageTitle") is { } title) SetLabelIcon(title, icons[_selectedNavigation], p.Text);
    }

    private void SetButtonIcon(SimpleButton button, string name, Color color)
    {
        button.ImageOptions.SvgImage = UiIcon(name, color);
        // SvgImageSize DevExpress tarafından DPI'ya ölçeklenir; burada mantıksal piksel kullanılır.
        var size = 18;
        button.ImageOptions.SvgImageSize = new Size(size, size);
        button.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        button.ImageOptions.ImageToTextIndent = 8;
    }

    private void SetLabelIcon(LabelControl label, string name, Color color)
    {
        label.ImageOptions.SvgImage = UiIcon(name, color);
        var size = label.Name is "lblBrand" or "lblPageTitle" ? 24 : 16;
        label.ImageOptions.SvgImageSize = new Size(size, size);
        label.ImageAlignToText = ImageAlignToText.LeftCenter;
    }

    private SvgImage UiIcon(string name, Color color)
    {
        var key = (name, color.ToArgb());
        if (_uiIcons.TryGetValue(key, out var icon)) return icon;
        var shape = name switch
        {
            "home" => "<path d='M3 11 12 3 21 11M5 10V21H10V15H14V21H19V10'/>",
            "cart" => "<path d='M2 3H5L8 16H19L22 6H6'/><circle cx='9' cy='21' r='1'/><circle cx='18' cy='21' r='1'/>",
            "car" => "<path d='M4 10 6 4H18L20 10M3 10H21V19H3ZM6 19V21M18 19V21M6 14H8M16 14H18'/>",
            "users" => "<circle cx='9' cy='7' r='4'/><path d='M2 21V18C2 12 16 12 16 18V21M17 4C22 4 22 11 17 11M19 14C22 14 23 17 23 21'/>",
            "truck" => "<path d='M2 5H15V17H2ZM15 9H19L22 13V17H15'/><circle cx='6' cy='19' r='2'/><circle cx='18' cy='19' r='2'/>",
            "bot" => "<rect x='3' y='7' width='18' height='14' rx='3'/><path d='M12 3V7M8 17H16'/><circle cx='8' cy='12' r='1'/><circle cx='16' cy='12' r='1'/>",
            "arrows" => "<path d='M7 3V20M3 7 7 3 11 7M17 21V4M13 17 17 21 21 17'/>",
            "plus" => "<path d='M12 3V21M3 12H21'/>",
            "trash" => "<path d='M3 6H21M9 6V3H15V6M6 6 7 21H17L18 6M10 10V17M14 10V17'/>",
            "clear" => "<path d='M5 5 19 19M19 5 5 19'/>",
            "refresh" => "<path d='M20 9A8 8 0 0 0 5 6L3 9M3 3V9H9M4 15A8 8 0 0 0 19 18L21 15M21 21V15H15'/>",
            "save" => "<path d='M3 3H18L21 6V21H3ZM7 3V9H17V3M7 21V14H17V21'/>",
            "file" => "<path d='M5 2H14L20 8V22H5ZM14 2V8H20M8 12H16M8 16H16'/>",
            "check" => "<circle cx='12' cy='12' r='10'/><path d='M6 12 10 16 18 8'/>",
            "settings" => "<circle cx='12' cy='12' r='4'/><path d='M12 1V4M12 20V23M1 12H4M20 12H23M4 4 6 6M18 18 20 20M4 20 6 18M18 6 20 4'/>",
            _ => "<path d='M3 7 12 2 21 7V18L12 23 3 18ZM3 7 12 12 21 7M12 12V23M7 4 17 10'/>"
        };
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='24' height='24' viewBox='0 0 24 24'><g fill='none' stroke='{ColorTranslator.ToHtml(color)}' stroke-width='1.65' stroke-linecap='round' stroke-linejoin='round'>{shape}</g></svg>";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(svg));
        _uiIcons[key] = icon = SvgImage.FromStream(stream);
        return icon;
    }

    private void PaintReferencePanel(object? sender, PaintEventArgs e)
    {
        if (sender is not PanelControl panel || _uiColors is not { } p || panel.Width < 2 || panel.Height < 2) return;
        var metric = panel.Name.EndsWith("Metric");
        var framed = metric || panel.Name.EndsWith("Editor") || panel.Name is "pnlSaleHistory" or "pnlSalesLists";
        if (!framed && panel.Name != "pnlNavigation") return;
        var bounds = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = Math.Max(3, Math.Min(10 * DeviceDpi / 96f, Math.Min(bounds.Width, bounds.Height) / 2f));
        using var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90); path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90); path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90); path.CloseFigure();
        if (panel.Name == "pnlNavigation")
        {
            using var gradient = new LinearGradientBrush(bounds, p.Sidebar, Mix(p.Sidebar, Color.Black, .10f), LinearGradientMode.Vertical);
            e.Graphics.FillPath(gradient, path);
        }
        using var pen = new Pen(p.Border);
        e.Graphics.DrawPath(pen, path);
        if (metric)
        {
            var accent = panel.Name switch { "pnlSalesMetric" => p.Success, "pnlCriticalMetric" => Color.FromArgb(218, 160, 60), _ => p.Accent };
            using var top = new Pen(accent, Math.Max(2, panel.Font.Height / 7));
            e.Graphics.DrawLine(top, radius, 1, panel.Width - radius, 1);
        }
    }
}
