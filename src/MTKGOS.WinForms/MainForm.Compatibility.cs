using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Compatibility;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private readonly ICompatibilityService _compatibilityService;
    private CompatibilityControls? _compatibilityUi;
    private IReadOnlyList<CompatibilityRow> _compatibilityRows = [];
    private VehicleModelRow? _selectedVehicle;
    private CompatibilityRow? _selectedCompatibility;
    private bool _rebindingCompatibility;

    private void InitializeCompatibility()
    {
        // Designer'da görünür tutulan yeni sayfa, çalışırken menüden açılır.
        var panel = FindControl<PanelControl>("pnlCompatibility");
        if (panel is not null) panel.Visible = false;
        var button = FindControl<SimpleButton>("btnCompatibility");
        if (button is not null)
            button.Click += async (_, _) => await RunNavigationAsync(OpenCompatibilityAsync);
    }

    private async Task OpenCompatibilityAsync()
    {
        _compatibilityUi ??= BindCompatibilityControls();
        ShowDataPage(_compatibilityUi.Panel, "Araç Uyumluluğu");
        await EnsureDatabaseReadyAsync();
        await RefreshCompatibilityAsync();
    }

    private CompatibilityControls BindCompatibilityControls()
    {
        var missing = new List<string>();
        T Need<T>(string name) where T : Control => NeedControl<T>(name, missing);
        var panel = Need<PanelControl>("pnlCompatibility");
        var linkGrid = Need<GridControl>("grdCompatibility");
        var vehicleGrid = Need<GridControl>("grdVehicles");
        var search = Need<SearchControl>("searchCompatibility");
        var vehicleFilter = Need<LookUpEdit>("lookUpVehicleFilter");
        var filterYear = Need<SpinEdit>("spinCompatibilityFilterYear");
        var part = Need<LookUpEdit>("lookUpCompatibilityPart");
        var vehicle = Need<LookUpEdit>("lookUpCompatibilityVehicle");
        var engine = Need<TextEdit>("txtCompatibilityEngine");
        var yearFrom = Need<SpinEdit>("spinCompatibilityYearFrom");
        var yearTo = Need<SpinEdit>("spinCompatibilityYearTo");
        var brand = Need<TextEdit>("txtVehicleBrand");
        var model = Need<TextEdit>("txtVehicleModel");
        var newLink = Need<SimpleButton>("btnNewCompatibility");
        var saveLink = Need<SimpleButton>("btnSaveCompatibility");
        var deleteLink = Need<SimpleButton>("btnDeleteCompatibility");
        var refresh = Need<SimpleButton>("btnRefreshCompatibility");
        var clearFilters = Need<SimpleButton>("btnClearCompatibilityFilters");
        var toolbar = Need<PanelControl>("pnlCompatibilityToolbar");
        var yearCaption = Need<LabelControl>("lblCompatibilityYearFilterCaption");
        var newVehicle = Need<SimpleButton>("btnNewVehicle");
        var saveVehicle = Need<SimpleButton>("btnSaveVehicle");
        var deleteVehicle = Need<SimpleButton>("btnDeleteVehicle");
        if (missing.Count > 0)
            throw new BusinessRuleException("Araç uyumluluğu ekranında şu kontroller eksik veya adları farklı:\n\n" + string.Join("\n", missing));
        if (linkGrid.MainView is not GridView linkView || vehicleGrid.MainView is not GridView vehicleView)
            throw new BusinessRuleException("Uyumluluk ve araç tablolarının ana görünümü GridView olmalıdır.");
        foreach (var view in new[] { linkView, vehicleView })
        {
            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsCustomization.AllowGroup = false;
        }
        ConfigureLookup(part, "Parça seçiniz", nameof(PartRow.Name), nameof(PartRow.Id),
            new LookUpColumnInfo(nameof(PartRow.Code), "Kod"), new LookUpColumnInfo(nameof(PartRow.Name), "Parça"));
        foreach (var lookup in new[] { vehicle, vehicleFilter })
            ConfigureLookup(lookup, ReferenceEquals(lookup, vehicle) ? "Araç modeli seçiniz" : "Tüm araç modelleri",
                nameof(VehicleModelRow.DisplayName), nameof(VehicleModelRow.Id),
                new LookUpColumnInfo(nameof(VehicleModelRow.Brand), "Marka"), new LookUpColumnInfo(nameof(VehicleModelRow.Model), "Model"));
        foreach (var spin in new[] { filterYear, yearFrom, yearTo })
        {
            spin.Properties.MinValue = ReferenceEquals(spin, filterYear) ? 0 : PartVehicleCompatibility.MinimumYear;
            spin.Properties.MaxValue = PartVehicleCompatibility.MaximumYear;
            spin.Properties.IsFloatValue = false;
            spin.Properties.Mask.EditMask = "d";
        }
        // İşlem düğmeleri sabit kalır; kısa pencerede alanlara kaydırarak ulaşılır.
        var editor = Need<PanelControl>("pnlCompatibilityEditor");
        var actions = new Panel { Dock = DockStyle.Bottom, Height = saveLink.Height + saveLink.Left * 2, BackColor = Color.Transparent };
        var fields = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
        var inputs = editor.Controls.Cast<Control>().Where(c => c != saveLink && c != deleteLink).ToArray();
        editor.SuspendLayout();
        foreach (var control in inputs) fields.Controls.Add(control);
        actions.Controls.Add(saveLink);
        actions.Controls.Add(deleteLink);
        saveLink.Top = deleteLink.Top = saveLink.Left;
        editor.Controls.Add(fields);
        editor.Controls.Add(actions);
        editor.ResumeLayout(true);
        // Mevcut kontroller dar pencerede alt satıra geçer; hiçbir işlem düğmesi taşmaz.
        var arrangingToolbar = false;
        void ArrangeToolbar()
        {
            if (arrangingToolbar || toolbar.IsDisposed || toolbar.ClientSize.Width == 0) return;
            arrangingToolbar = true;
            toolbar.SuspendLayout();
            try
            {
                var height = refresh.Height;
                var scale = height / 32f;
                var gap = Math.Max(6, (int)(8 * scale));
                var padding = Math.Max(8, (int)(16 * scale));
                var available = Math.Max(1, toolbar.ClientSize.Width - 2 * padding);
                var x = padding; var y = padding;
                using var graphics = toolbar.CreateGraphics();
                int ButtonWidth(SimpleButton button, int logicalWidth) => Math.Max((int)(logicalWidth * scale),
                    TextRenderer.MeasureText(graphics, button.Text, button.Appearance.Font).Width + height);
                var groups = new (Control[] Controls, int[] Widths)[]
                {
                    ([search], [(int)(300 * scale)]),
                    ([vehicleFilter], [(int)(250 * scale)]),
                    ([yearCaption, filterYear], [TextRenderer.MeasureText(graphics, yearCaption.Text, yearCaption.Appearance.Font).Width + gap, (int)(80 * scale)]),
                    ([newLink], [ButtonWidth(newLink, 150)]),
                    ([refresh], [ButtonWidth(refresh, 110)]),
                    ([clearFilters], [ButtonWidth(clearFilters, 138)])
                };
                foreach (var group in groups)
                {
                    var width = Math.Min(available, group.Widths.Sum() + gap * (group.Controls.Length - 1));
                    if (x > padding && x + width > toolbar.ClientSize.Width - padding)
                    { x = padding; y += height + gap; }
                    for (var i = 0; i < group.Controls.Length; i++)
                    {
                        var controlWidth = Math.Min(group.Widths[i], padding + available - x);
                        group.Controls[i].Bounds = new Rectangle(x, y, Math.Max(1, controlWidth), height);
                        x += controlWidth + gap;
                    }
                }
                toolbar.Height = y + height + padding;
            }
            finally { toolbar.ResumeLayout(false); arrangingToolbar = false; }
        }
        toolbar.Layout += (_, _) => ArrangeToolbar();
        toolbar.SizeChanged += (_, _) => ArrangeToolbar();
        ArrangeToolbar();
        filterYear.ToolTip = "0: tüm yıllar. Diğer değerler yalnızca o yılı kapsayan kayıtları gösterir.";
        engine.Properties.MaxLength = 100;
        brand.Properties.MaxLength = 60;
        model.Properties.MaxLength = 80;
        search.EditValueChanged += (_, _) => ApplyCompatibilityFilter();
        vehicleFilter.EditValueChanged += (_, _) => ApplyCompatibilityFilter();
        filterYear.EditValueChanged += (_, _) => ApplyCompatibilityFilter();
        clearFilters.Click += (_, _) => { ClearCompatibilityFilters(); ApplyCompatibilityFilter(); };
        newLink.Click += (_, _) => ClearCompatibilityEditor();
        newVehicle.Click += (_, _) => ClearVehicleEditor();
        linkView.FocusedRowChanged += (_, _) => SelectCompatibilityRow();
        linkView.RowClick += (_, _) => SelectCompatibilityRow();
        vehicleView.FocusedRowChanged += (_, _) => SelectVehicleRow();
        vehicleView.RowClick += (_, _) => SelectVehicleRow();
        saveLink.Click += async (_, _) => await RunCatalogActionAsync(SaveCompatibilityAsync);
        deleteLink.Click += async (_, _) => await RunCatalogActionAsync(DeleteCompatibilityAsync);
        saveVehicle.Click += async (_, _) => await RunCatalogActionAsync(SaveVehicleAsync);
        deleteVehicle.Click += async (_, _) => await RunCatalogActionAsync(DeleteVehicleAsync);
        refresh.Click += async (_, _) => await RunCatalogActionAsync(() => RefreshCompatibilityAsync());
        return new CompatibilityControls(panel, linkGrid, linkView, vehicleGrid, vehicleView, search,
            vehicleFilter, filterYear, part, vehicle, engine, yearFrom, yearTo, brand, model,
            saveLink, deleteLink, saveVehicle, deleteVehicle);
    }

    private async Task RefreshCompatibilityAsync(Guid? linkId = null, Guid? vehicleId = null)
    {
        var ui = _compatibilityUi!;
        var keepLink = linkId ?? _selectedCompatibility?.Id;
        var keepVehicle = vehicleId ?? _selectedVehicle?.Id;
        var parts = await RunDatabaseAsync(() => _catalog.ListPartsAsync(_catalogLifetime.Token));
        var vehicles = await RunDatabaseAsync(() => _compatibilityService.ListVehiclesAsync(_catalogLifetime.Token));
        var links = await RunDatabaseAsync(() => _compatibilityService.ListLinksAsync(token: _catalogLifetime.Token));
        if (IsDisposed) return;
        _compatibilityRows = links;
        _rebindingCompatibility = true;
        try
        {
            var filter = ui.VehicleFilter.EditValue;
            var editVehicle = ui.Vehicle.EditValue;
            var editPart = ui.Part.EditValue;
            ui.Part.Properties.DataSource = parts.ToList();
            ui.Part.EditValue = editPart is Guid p && parts.Any(x => x.Id == p) ? p : null;
            ui.Vehicle.Properties.DataSource = vehicles.ToList();
            ui.Vehicle.EditValue = editVehicle is Guid v && vehicles.Any(x => x.Id == v) ? v : null;
            ui.VehicleFilter.Properties.DataSource = vehicles.ToList();
            ui.VehicleFilter.EditValue = filter is Guid f && vehicles.Any(x => x.Id == f) ? f : null;
            UpdateGrid(ui.VehicleGrid, ui.VehicleView, vehicles.ToList(), () =>
            {
                SetColumn(ui.VehicleView, nameof(VehicleModelRow.Id), "Kimlik", false);
                SetColumn(ui.VehicleView, nameof(VehicleModelRow.Version), "Sürüm", false);
                SetColumn(ui.VehicleView, nameof(VehicleModelRow.DisplayName), "Tam ad", false);
                SetColumn(ui.VehicleView, nameof(VehicleModelRow.Brand), "Marka");
                SetColumn(ui.VehicleView, nameof(VehicleModelRow.Model), "Model");
            });
            _selectedCompatibility = links.SingleOrDefault(x => x.Id == keepLink);
            _selectedVehicle = vehicles.SingleOrDefault(x => x.Id == keepVehicle);
            if (_selectedVehicle is { } selectedVehicle)
                ui.VehicleView.FocusedRowHandle = ui.VehicleView.LocateByValue(nameof(VehicleModelRow.Id), selectedVehicle.Id);
        }
        finally { _rebindingCompatibility = false; }
        ApplyCompatibilityFilter();
        if (_selectedVehicle is not null) FillVehicleEditor(_selectedVehicle);
        else ClearVehicleEditor();
    }

    private void ApplyCompatibilityFilter()
    {
        if (_rebindingCompatibility || _compatibilityUi is not { } ui) return;
        var filter = new CompatibilityFilter(ui.VehicleFilter.EditValue is Guid id ? id : null,
            decimal.ToInt32(ui.FilterYear.Value), ui.Search.Text);
        var rows = _compatibilityRows.Where(filter.Matches).ToList();
        var selected = rows.SingleOrDefault(x => x.Id == _selectedCompatibility?.Id);
        _rebindingCompatibility = true;
        try
        {
            UpdateGrid(ui.LinkGrid, ui.LinkView, rows, () =>
            {
                SetColumn(ui.LinkView, nameof(CompatibilityRow.Id), "Kimlik", false);
                SetColumn(ui.LinkView, nameof(CompatibilityRow.PartId), "Parça kimliği", false);
                SetColumn(ui.LinkView, nameof(CompatibilityRow.VehicleModelId), "Araç kimliği", false);
                SetColumn(ui.LinkView, nameof(CompatibilityRow.Version), "Sürüm", false);
                SetColumn(ui.LinkView, nameof(CompatibilityRow.Brand), "Marka", false);
                SetColumn(ui.LinkView, nameof(CompatibilityRow.Model), "Model", false);
                SetColumn(ui.LinkView, nameof(CompatibilityRow.PartCode), "Parça Kodu");
                SetColumn(ui.LinkView, nameof(CompatibilityRow.PartName), "Parça Adı");
                SetColumn(ui.LinkView, nameof(CompatibilityRow.VehicleName), "Araç Modeli");
                SetColumn(ui.LinkView, nameof(CompatibilityRow.Engine), "Motor");
                SetColumn(ui.LinkView, nameof(CompatibilityRow.YearFrom), "İlk Yıl");
                SetColumn(ui.LinkView, nameof(CompatibilityRow.YearTo), "Son Yıl");
            });
            if (selected is not null)
                ui.LinkView.FocusedRowHandle = ui.LinkView.LocateByValue(nameof(CompatibilityRow.Id), selected.Id);
        }
        finally { _rebindingCompatibility = false; }
        if (selected is not null) FillCompatibilityEditor(selected);
        else ClearCompatibilityEditor();
    }

    private void ClearCompatibilityFilters()
    {
        if (_compatibilityUi is not { } ui) return;
        _rebindingCompatibility = true;
        try { ui.Search.Text = ""; ui.VehicleFilter.EditValue = null; ui.FilterYear.Value = 0; }
        finally { _rebindingCompatibility = false; }
    }

    private void SelectCompatibilityRow()
    {
        if (!_rebindingCompatibility && _compatibilityUi?.LinkView.GetFocusedRow() is CompatibilityRow row)
            FillCompatibilityEditor(row);
    }
    private void FillCompatibilityEditor(CompatibilityRow row)
    {
        var ui = _compatibilityUi!;
        _selectedCompatibility = row;
        ui.Part.EditValue = row.PartId;
        ui.Vehicle.EditValue = row.VehicleModelId;
        ui.Engine.Text = row.Engine;
        ui.YearFrom.Value = row.YearFrom;
        ui.YearTo.Value = row.YearTo;
        ui.SaveLink.Text = "Güncelle";
        ui.DeleteLink.Enabled = true;
    }
    private void ClearCompatibilityEditor()
    {
        if (_compatibilityUi is not { } ui) return;
        _selectedCompatibility = null;
        ui.Part.EditValue = null;
        ui.Vehicle.EditValue = ui.VehicleFilter.EditValue;
        ui.Engine.Text = "";
        ui.YearFrom.Value = 2015;
        ui.YearTo.Value = 2020;
        ui.SaveLink.Text = "Kaydet";
        ui.DeleteLink.Enabled = false;
    }
    private void SelectVehicleRow()
    {
        if (!_rebindingCompatibility && _compatibilityUi?.VehicleView.GetFocusedRow() is VehicleModelRow row)
            FillVehicleEditor(row);
    }
    private void FillVehicleEditor(VehicleModelRow row)
    {
        var ui = _compatibilityUi!;
        _selectedVehicle = row;
        ui.Brand.Text = row.Brand;
        ui.Model.Text = row.Model;
        ui.SaveVehicle.Text = "Güncelle";
        ui.DeleteVehicle.Enabled = true;
    }
    private void ClearVehicleEditor()
    {
        if (_compatibilityUi is not { } ui) return;
        _selectedVehicle = null;
        ui.Brand.Text = "";
        ui.Model.Text = "";
        ui.SaveVehicle.Text = "Kaydet";
        ui.DeleteVehicle.Enabled = false;
    }

    private async Task SaveVehicleAsync()
    {
        var ui = _compatibilityUi!;
        var input = new VehicleModelInput(ui.Brand.Text, ui.Model.Text);
        Guid id;
        if (_selectedVehicle is { } selected)
        {
            id = selected.Id;
            await RunDatabaseAsync(() => _compatibilityService.UpdateVehicleAsync(id, input, selected.Version, _catalogLifetime.Token));
        }
        else id = await RunDatabaseAsync(() => _compatibilityService.CreateVehicleAsync(input, _catalogLifetime.Token));
        await RefreshCompatibilityAsync(vehicleId: id);
        if (!IsDisposed && _selectedCompatibility is null) ui.Vehicle.EditValue = id;
    }
    private async Task DeleteVehicleAsync()
    {
        if (_selectedVehicle is not { } row) throw new BusinessRuleException("Alt araç listesinden silinecek modeli seçiniz.");
        if (XtraMessageBox.Show(this, $"{row.DisplayName} araç kartı silinsin mi?\nUyumluluk kaydı varsa silme engellenir.",
            "Araç silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunDatabaseAsync(() => _compatibilityService.DeleteVehicleAsync(row.Id, row.Version, _catalogLifetime.Token));
        _selectedVehicle = null;
        await RefreshCompatibilityAsync();
    }
    private async Task SaveCompatibilityAsync()
    {
        var ui = _compatibilityUi!;
        if (ui.Part.EditValue is not Guid partId || ui.Vehicle.EditValue is not Guid vehicleId)
            throw new BusinessRuleException("Listeden parça ve araç modeli seçiniz.");
        int ReadYear(SpinEdit edit)
        {
            if (!edit.DoValidate() || edit.Value != decimal.Truncate(edit.Value) ||
                edit.Value < PartVehicleCompatibility.MinimumYear || edit.Value > PartVehicleCompatibility.MaximumYear)
                throw new BusinessRuleException("Yıl alanlarına 1900–2100 arasında tam sayı giriniz.");
            return decimal.ToInt32(edit.Value);
        }
        var input = new CompatibilityInput(partId, vehicleId, ui.Engine.Text, ReadYear(ui.YearFrom), ReadYear(ui.YearTo));
        Guid id;
        if (_selectedCompatibility is { } selected)
        {
            id = selected.Id;
            await RunDatabaseAsync(() => _compatibilityService.UpdateLinkAsync(id, input, selected.Version, _catalogLifetime.Token));
        }
        else id = await RunDatabaseAsync(() => _compatibilityService.CreateLinkAsync(input, _catalogLifetime.Token));
        // Yeni/değişen kaydın aktif filtre yüzünden kaybolmuş görünmesini önler.
        ClearCompatibilityFilters();
        await RefreshCompatibilityAsync(linkId: id);
    }
    private async Task DeleteCompatibilityAsync()
    {
        if (_selectedCompatibility is not { } row) throw new BusinessRuleException("Üst uyumluluk listesinden bir kayıt seçiniz.");
        if (XtraMessageBox.Show(this, $"{row.PartCode} / {row.VehicleName}\nYalnızca bu uyumluluk ilişkisi kaldırılsın mı?\nParça ve araç kartları korunur.",
            "Uyumluluk silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunDatabaseAsync(() => _compatibilityService.DeleteLinkAsync(row.Id, row.Version, _catalogLifetime.Token));
        _selectedCompatibility = null;
        await RefreshCompatibilityAsync();
    }

    private sealed record CompatibilityControls(PanelControl Panel, GridControl LinkGrid, GridView LinkView,
        GridControl VehicleGrid, GridView VehicleView, SearchControl Search, LookUpEdit VehicleFilter,
        SpinEdit FilterYear, LookUpEdit Part, LookUpEdit Vehicle, TextEdit Engine, SpinEdit YearFrom,
        SpinEdit YearTo, TextEdit Brand, TextEdit Model, SimpleButton SaveLink, SimpleButton DeleteLink,
        SimpleButton SaveVehicle, SimpleButton DeleteVehicle);
}
