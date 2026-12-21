using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using System.IO;
using MTKGOS.Application.Appearance;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.WinForms.Appearance;
using MTKGOS.WinForms.Export;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private readonly AppearanceStore _appearanceStore;
    private AppAppearance _appearance = new();
    private SimpleButton? _excelButton, _pdfButton;
    private PictureEdit? _brandLogo;
    private bool _userFeaturesReady;
    private Font? _brandFont;

    private void InitializeUserFeatures()
    {
        // Designer'da dosya açılmaz veya dinamik kontrol oluşturulmaz.
        Shown += (_, _) => SetupUserFeatures();
        FormClosed += (_, _) => { var image = _brandLogo?.Image; if (_brandLogo is not null) _brandLogo.Image = null; image?.Dispose(); _brandFont?.Dispose(); };
    }

    internal void SetupUserFeatures()
    {
        if (_userFeaturesReady) return;
        _userFeaturesReady = true;
        var header = FindControl<PanelControl>("pnlHeader");
        if (header is null) return;
        var scale = FindControl<PanelControl>("pnlNavigation")?.Width / 220f ?? 1f;
        Rectangle Scaled(int x, int y, int width, int height) => Rectangle.Round(new RectangleF(x * scale, y * scale, width * scale, height * scale));
        var actions = new PanelControl { Name = "pnlHeaderActions", Dock = DockStyle.Right, Width = (int)(364 * scale), BorderStyle = BorderStyles.NoBorder };
        header.Controls.Add(actions); actions.BringToFront();
        var settingsButton = new SimpleButton { Name = "btnAppearance", Text = "Görünüm", Bounds = Scaled(8, 20, 110, 32) };
        _excelButton = new SimpleButton { Name = "btnExportExcel", Text = "Excel'e Aktar", Bounds = Scaled(126, 20, 110, 32) };
        _pdfButton = new SimpleButton { Name = "btnExportPdf", Text = "PDF'ye Aktar", Bounds = Scaled(244, 20, 110, 32) };
        actions.Controls.AddRange([settingsButton, _excelButton, _pdfButton]);
        if (FindControl<PanelControl>("pnlNavigation") is { } navigation)
        {
            _brandLogo = new PictureEdit { Name = "picApplicationLogo", Bounds = Scaled(12, 22, 48, 48), Visible = false };
            _brandLogo.Properties.BorderStyle = BorderStyles.NoBorder;
            _brandLogo.Properties.SizeMode = PictureSizeMode.Zoom;
            _brandLogo.Properties.ShowMenu = false;
            navigation.Controls.Add(_brandLogo); _brandLogo.BringToFront();
        }
        settingsButton.Click += (_, _) =>
        {
            using var dialog = new AppearanceDialog(_appearance, _appearanceStore);
            if (dialog.ShowDialog(this) == DialogResult.OK && dialog.SavedSettings is { } saved) ApplyAppearance(saved);
        };
        _excelButton.Click += (_, _) => ExportVisibleGrid(pdf: false);
        _pdfButton.Click += (_, _) => ExportVisibleGrid(pdf: true);
        foreach (var grid in Descendants(this).OfType<GridControl>())
            if (grid.MainView is GridView view)
            { view.RowCountChanged += (_, _) => UpdateFeatureActions(); view.ColumnFilterChanged += (_, _) => UpdateFeatureActions(); }
        var loaded = _appearanceStore.Load();
        ApplyAppearance(loaded.Settings);
        UpdateFeatureActions();
        if (loaded.Warning is not null) XtraMessageBox.Show(this, loaded.Warning, "Görünüm", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ApplyAppearance(AppAppearance settings)
    {
        _appearance = settings;
        UserLookAndFeel.Default.SetSkinStyle(settings.Theme switch
        { AppTheme.Dark => "Office 2019 Black", AppTheme.Blue => "Office 2016 Colorful", _ => "Office 2019 Colorful" });
        // Eski Designer'daki siyah metin/beyaz kart zorlamaları koyu temayı örtmesin.
        foreach (var control in Descendants(this))
        {
            if (control is LabelControl label) label.Appearance.Options.UseForeColor = false;
            if (control is PanelControl panel) panel.Appearance.Options.UseBackColor = false;
        }
        Text = settings.ApplicationName + " · Araç Yedek Parça Yönetimi";
        SetLabel("lblBrand", settings.ApplicationName);
        SetLabel("lblTagline", settings.Tagline);
        if (_brandLogo is { } picture)
        {
            var previous = picture.Image; picture.Image = null; previous?.Dispose();
            if (settings.LogoFileName.Length > 0)
                try { picture.Image = LogoImages.Load(_appearanceStore.LogoPath(settings.LogoFileName)); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OutOfMemoryException) { }
            picture.Visible = picture.Image is not null;
        }
        if (FindControl<LabelControl>("lblBrand") is { } brand)
        {
            var scale = brand.Parent!.Width / 220f;
            brand.Left = (int)((_brandLogo?.Visible == true ? 72 : 24) * scale);
            brand.Width = brand.Parent.Width - brand.Left - (int)(12 * scale);
            brand.AutoEllipsis = true;
            brand.ToolTip = settings.ApplicationName;
            var size = 20f;
            while (size > 11)
            {
                using var font = new Font("Segoe UI", size, FontStyle.Bold);
                if (TextRenderer.MeasureText(settings.ApplicationName, font).Width <= brand.Width) break;
                size--;
            }
            var oldFont = _brandFont;
            _brandFont = new Font("Segoe UI", size, FontStyle.Bold);
            brand.Appearance.Font = _brandFont; brand.Appearance.Options.UseFont = true;
            oldFont?.Dispose();
        }
        if (FindControl<LabelControl>("lblTagline") is { } tagline)
        { tagline.AutoSizeMode = LabelAutoSizeMode.None; tagline.Size = new Size(tagline.Parent!.Width - tagline.Left - 12, 28); tagline.AutoEllipsis = true; }
        var accent = Color.FromArgb(settings.AccentArgb);
        foreach (var button in new[] { _excelButton, _pdfButton })
            if (button is not null)
            {
                button.ButtonStyle = BorderStyles.Simple;
                button.Appearance.BackColor = accent;
                button.Appearance.ForeColor = accent.GetBrightness() > .6 ? Color.Black : Color.White;
                button.Appearance.Options.UseBackColor = button.Appearance.Options.UseForeColor = true;
            }
        foreach (var name in new[] { "lblPartsValue", "lblCriticalValue", "lblSalesValue", "lblMovementValue" })
            if (FindControl<LabelControl>(name) is { } metric)
            { metric.Appearance.ForeColor = accent; metric.Appearance.Options.UseForeColor = true; }
    }

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        { yield return child; foreach (var nested in Descendants(child)) yield return nested; }
    }

    private List<(GridControl Grid, string Caption)> VisibleExportGrids()
    {
        string Caption(string name) => name switch
        {
            "grdParts" => "Parça Kataloğu", "grdStockMovements" => "Stok Hareketleri",
            "grdContacts" => FindControl<LabelControl>("lblPageTitle")?.Text ?? "Kayıtlar",
            "grdCompatibility" => "Parça Araç Uyumluluğu", "grdVehicles" => "Araç Modelleri",
            "grdSaleCart" => "Satış Sepeti", "grdSalesHistory" => "Satış Geçmişi", "grdAiStock" => "Kritik Stok",
            _ => name
        };
        return Descendants(this).OfType<GridControl>().Where(x => x.Visible && x.MainView is GridView)
            .Select(x => (x, Caption(x.Name))).ToList();
    }

    private void UpdateFeatureActions()
    {
        var enabled = !_catalogBusy && VisibleExportGrids().Any(x => ((GridView)x.Grid.MainView).DataRowCount > 0);
        if (_excelButton is not null) _excelButton.Enabled = enabled;
        if (_pdfButton is not null) _pdfButton.Enabled = enabled;
    }

    private void ExportVisibleGrid(bool pdf)
    {
        if (_catalogBusy) return;
        var targets = VisibleExportGrids().Where(x => ((GridView)x.Grid.MainView).DataRowCount > 0).ToList();
        if (targets.Count == 0)
        { XtraMessageBox.Show(this, "Açık tabloda dışa aktarılacak kayıt yok.", "Dışa aktarım"); return; }
        var selected = 0;
        if (targets.Count > 1)
        {
            using var picker = new XtraForm { Text = "Dışa aktarılacak tablo", ClientSize = new Size(430, 115),
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent };
            var list = new ComboBoxEdit { Bounds = new Rectangle(16, 16, 398, 30) };
            list.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            list.Properties.Items.AddRange(targets.Select(x => (object)x.Caption).ToArray()); list.SelectedIndex = 0;
            var ok = new SimpleButton { Text = "Devam", Bounds = new Rectangle(304, 65, 110, 32), DialogResult = DialogResult.OK };
            picker.Controls.AddRange([list, ok]); picker.AcceptButton = ok;
            picker.AutoScaleDimensions = new SizeF(96, 96); picker.AutoScaleMode = AutoScaleMode.Dpi;
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            selected = list.SelectedIndex;
        }
        var target = targets[selected];
        var ext = pdf ? "pdf" : "xlsx";
        using var save = new SaveFileDialog { Title = target.Caption + " dışa aktar", Filter = pdf ? "PDF belgesi|*.pdf" : "Excel çalışma kitabı|*.xlsx",
            DefaultExt = ext, AddExtension = true, OverwritePrompt = true, CheckPathExists = true,
            FileName = target.Caption + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "." + ext };
        if (save.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            UseWaitCursor = true;
            GridExportService.Export(target.Grid, target.Caption, _appearance.ApplicationName, save.FileName, pdf);
            XtraMessageBox.Show(this, "Dosya kaydedildi:\n" + save.FileName, "Dışa aktarım", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (ArgumentException ex) { XtraMessageBox.Show(this, ex.Message, "Dışa aktarım", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        catch (Exception)
        { XtraMessageBox.Show(this, "Dosya kaydedilemedi. Hedef dosya başka programda açıksa kapatıp yazma izni olan bir klasörde yeniden deneyiniz.", "Dışa aktarım", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { UseWaitCursor = false; }
    }
}
