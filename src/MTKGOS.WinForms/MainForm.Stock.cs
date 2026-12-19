using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Stock;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Stock;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private readonly IStockService _stockService = new EfStockService(InventoryDatabase.DefaultPath);
    private StockControls? _stockControls;
    private IReadOnlyList<PartRow> _stockParts = [];
    private IReadOnlyList<StockMovementRow> _stockRows = [];
    private bool _rebindingStock;

    private void grdStockMovements_Click(object? sender, EventArgs e)
    {
        // Designer'da kalmış Click bağlantısını destekler. Geçmiş tablosuna
        // tıklamak stok değiştirmez; giriş ve çıkış işlemleri düğmelerden yapılır.
    }

    private void InitializeStock()
    {
        var button = FindControl<SimpleButton>("btnStockMovements");
        if (button is not null)
            button.Click += async (_, _) => await RunCatalogActionAsync(OpenStockAsync);
    }

    private async Task OpenStockAsync()
    {
        _stockControls ??= BindStockControls();
        await _catalog.InitializeAsync(_catalogLifetime.Token);
        await ReloadStockAsync();
        if (IsDisposed) return;
        ShowDataPage(_stockControls.Panel, "Stok Hareketleri");
    }

    private StockControls BindStockControls()
    {
        var missing = new List<string>();
        T Need<T>(string name) where T : Control
        {
            var item = FindControl<T>(name);
            if (item is null) missing.Add($"{name} ({typeof(T).Name})");
            return item!;
        }
        var panel = Need<PanelControl>("pnlStock");
        var grid = Need<GridControl>("grdStockMovements");
        var search = Need<SearchControl>("searchStockMovements");
        var part = Need<LookUpEdit>("lookUpStockPart");
        var quantity = Need<SpinEdit>("spinMovementQuantity");
        var reference = Need<MemoEdit>("memoMovementReference");
        var available = Need<LabelControl>("lblSelectedStockValue");
        var receipt = Need<SimpleButton>("btnReceiveStock");
        var issue = Need<SimpleButton>("btnIssueStock");
        var refresh = Need<SimpleButton>("btnRefreshStock");
        if (missing.Count > 0)
            throw new BusinessRuleException("Stok ekranında şu kontroller eksik veya (Name) değeri farklı:\n\n" + string.Join("\n", missing));
        if (grid.MainView is not GridView view)
            throw new BusinessRuleException("grdStockMovements için ana görünüm GridView olmalıdır.");

        view.OptionsBehavior.Editable = false; // Geçmiş kayıtlar bu ekranda değiştirilmez.
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsCustomization.AllowGroup = false;
        part.Properties.DisplayMember = nameof(PartRow.Name);
        part.Properties.ValueMember = nameof(PartRow.Id);
        // Gizli panelde otomatik sütun oluşmasını beklemeyiz.
        part.Properties.Columns.Clear();
        part.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartRow.Code), "Kod"));
        part.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartRow.Name), "Parça"));
        part.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartRow.StockQuantity), "Stok"));
        part.Properties.PopupWidth = 480;
        part.Properties.NullText = "Parça seçiniz";
        part.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        quantity.Properties.MinValue = 1;
        quantity.Properties.MaxValue = int.MaxValue;
        quantity.Properties.IsFloatValue = false;
        quantity.Properties.Mask.EditMask = "d";
        quantity.Value = 1;
        reference.Properties.MaxLength = 200;

        part.EditValueChanged += (_, _) => { if (!_rebindingStock) UpdateAvailableStock(); };
        search.EditValueChanged += (_, _) => ApplyStockFilter();
        refresh.Click += async (_, _) => await RunCatalogActionAsync(() => ReloadStockAsync());
        receipt.Click += async (_, _) => await RunCatalogActionAsync(() => SubmitStockAsync(receipt: true));
        issue.Click += async (_, _) => await RunCatalogActionAsync(() => SubmitStockAsync(receipt: false));
        return new StockControls(panel, grid, view, search, part, quantity, reference, available);
    }

    private async Task ReloadStockAsync(Guid? selectedPartId = null)
    {
        var ui = _stockControls!;
        var keepId = selectedPartId ?? (ui.Part.EditValue is Guid id ? id : (Guid?)null);
        _stockParts = await _catalog.ListPartsAsync(_catalogLifetime.Token);
        _stockRows = await _stockService.ListMovementsAsync(_catalogLifetime.Token);
        var today = await _stockService.CountTodayAsync(_catalogLifetime.Token);
        if (IsDisposed) return;
        _rebindingStock = true;
        try
        {
            ui.Part.Properties.DataSource = _stockParts.ToList();
            ui.Part.EditValue = keepId is Guid selected && _stockParts.Any(x => x.Id == selected) ? selected : null;
        }
        finally { _rebindingStock = false; }
        UpdateAvailableStock();
        ApplyStockFilter();
        SetLabel("lblPartsValue", _stockParts.Count.ToString(CultureInfo.CurrentCulture));
        SetLabel("lblCriticalValue", _stockParts.Count(x => x.IsCritical).ToString(CultureInfo.CurrentCulture));
        SetLabel("lblMovementValue", today.ToString(CultureInfo.CurrentCulture));
    }

    private void UpdateAvailableStock()
    {
        if (_stockControls is not { } ui) return;
        var part = ui.Part.EditValue is Guid id ? _stockParts.SingleOrDefault(x => x.Id == id) : null;
        ui.Available.Text = part?.StockQuantity.ToString(CultureInfo.CurrentCulture) ?? "—";
    }

    private void ApplyStockFilter()
    {
        if (_stockControls is not { } ui) return;
        var text = ui.Search.Text.Trim();
        bool Contains(string value) => value.Contains(text, StringComparison.CurrentCultureIgnoreCase);
        ui.Grid.DataSource = _stockRows.Where(x => text.Length == 0 || Contains(x.PartCode) ||
            Contains(x.PartName) || Contains(x.Reference) || Contains(x.Operation)).ToList();
        ui.Grid.ForceInitialize();
        ui.View.PopulateColumns();
        SetColumn(ui.View, nameof(StockMovementRow.Id), "Kimlik", false);
        SetColumn(ui.View, nameof(StockMovementRow.PartId), "Parça kimliği", false);
        SetColumn(ui.View, nameof(StockMovementRow.Type), "Tür kodu", false);
        SetColumn(ui.View, nameof(StockMovementRow.Quantity), "Miktar", false);
        SetColumn(ui.View, nameof(StockMovementRow.OccurredAtUtc), "UTC", false);
        string[] order = [nameof(StockMovementRow.LocalTime), nameof(StockMovementRow.PartCode),
            nameof(StockMovementRow.PartName), nameof(StockMovementRow.Operation),
            nameof(StockMovementRow.Change), nameof(StockMovementRow.Reference)];
        string[] captions = ["Tarih / Saat", "Parça Kodu", "Parça Adı", "İşlem", "Stok Değişimi", "Açıklama"];
        for (var index = 0; index < order.Length; index++)
        {
            SetColumn(ui.View, order[index], captions[index]);
            var column = ui.View.Columns[order[index]];
            if (column is not null) column.VisibleIndex = index;
        }
        var date = ui.View.Columns[nameof(StockMovementRow.LocalTime)];
        if (date is not null)
        {
            date.DisplayFormat.FormatType = FormatType.DateTime;
            date.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm:ss";
        }
        ui.View.BestFitColumns();
    }

    private async Task SubmitStockAsync(bool receipt)
    {
        var ui = _stockControls!;
        if (ui.Part.EditValue is not Guid partId)
            throw new BusinessRuleException("Önce işlem yapılacak parçayı seçiniz.");
        if (!ui.Quantity.DoValidate() || ui.Quantity.Value < 1 ||
            ui.Quantity.Value != decimal.Truncate(ui.Quantity.Value) || ui.Quantity.Value > int.MaxValue)
            throw new BusinessRuleException("Miktar pozitif bir tam sayı olmalıdır.");
        var quantity = decimal.ToInt32(ui.Quantity.Value);
        var reference = ui.Reference.Text;
        if (receipt) await _stockService.ReceiveAsync(partId, quantity, reference, _catalogLifetime.Token);
        else await _stockService.IssueAsync(partId, quantity, reference, _catalogLifetime.Token);
        if (IsDisposed) return;
        // Başarılı kaydın ardından güncel DB verisini okuruz; yalnız etiketi artırmayız.
        await ReloadStockAsync(partId);
        if (_catalogReady) await ReloadPartsAsync();
        if (IsDisposed) return;
        ui.Reference.Text = string.Empty;
        ui.Quantity.Value = 1;
        XtraMessageBox.Show(this, "Stok hareketi kaydedildi.", "MTK-GOS", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private sealed record StockControls(PanelControl Panel, GridControl Grid, GridView View,
        SearchControl Search, LookUpEdit Part, SpinEdit Quantity, MemoEdit Reference, LabelControl Available);
}
