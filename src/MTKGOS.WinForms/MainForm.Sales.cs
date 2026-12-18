using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Contacts;
using MTKGOS.Application.Sales;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Sales;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private readonly ISalesService _salesService = new EfSalesService(InventoryDatabase.DefaultPath);
    private readonly SaleCart _saleCart = new();
    private SalesControls? _salesUi;
    private IReadOnlyList<PartRow> _saleParts = [];
    private Guid _checkoutRequestId = Guid.NewGuid();
    private bool _bindingSales;
    private static string Money(decimal amount) => amount.ToString("N2", CultureInfo.GetCultureInfo("tr-TR")) + " TL";

    private void InitializeSales()
    {
        var button = FindControl<SimpleButton>("btnSales");
        if (button is not null) button.Click += async (_, _) => await RunCatalogActionAsync(OpenSalesAsync);
    }
    private async Task OpenSalesAsync()
    {
        _salesUi ??= BindSalesControls();
        await _catalog.InitializeAsync(_catalogLifetime.Token);
        await RefreshSalesDataAsync();
        if (!IsDisposed) ShowDataPage(_salesUi.Panel, "Satışlar");
    }
    private SalesControls BindSalesControls()
    {
        var missing = new List<string>();
        T Need<T>(string name) where T : Control
        {
            var item = FindControl<T>(name);
            if (item is null) missing.Add($"{name} ({typeof(T).Name})");
            return item!;
        }
        var panel = Need<PanelControl>("pnlSales");
        var cartGrid = Need<GridControl>("grdSaleCart");
        var historyGrid = Need<GridControl>("grdSalesHistory");
        var customer = Need<LookUpEdit>("lookUpSaleCustomer");
        var part = Need<LookUpEdit>("lookUpSalePart");
        var quantity = Need<SpinEdit>("spinSaleQuantity");
        var price = Need<LabelControl>("lblSaleUnitPriceValue");
        var total = Need<LabelControl>("lblSaleTotalValue");
        var add = Need<SimpleButton>("btnAddToCart");
        var remove = Need<SimpleButton>("btnRemoveCartLine");
        var clear = Need<SimpleButton>("btnClearCart");
        var complete = Need<SimpleButton>("btnCompleteSale");
        var refresh = Need<SimpleButton>("btnRefreshSales");
        var details = Need<SimpleButton>("btnViewSale");
        if (missing.Count > 0) throw new BusinessRuleException("Satış ekranında eksik kontrol:\n" + string.Join("\n", missing));
        if (cartGrid.MainView is not GridView cartView || historyGrid.MainView is not GridView historyView)
            throw new BusinessRuleException("İki satış tablosunun ana görünümü GridView olmalıdır.");
        foreach (var view in new[] { cartView, historyView })
        {
            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsCustomization.AllowGroup = false;
        }
        ConfigureLookup(customer, "Müşteri seçiniz", nameof(ContactRow.Name), nameof(ContactRow.Id),
            new LookUpColumnInfo(nameof(ContactRow.Code), "Kod"), new LookUpColumnInfo(nameof(ContactRow.Name), "Müşteri"));
        ConfigureLookup(part, "Parça seçiniz", nameof(PartRow.Name), nameof(PartRow.Id),
            new LookUpColumnInfo(nameof(PartRow.Code), "Kod"), new LookUpColumnInfo(nameof(PartRow.Name), "Parça"),
            new LookUpColumnInfo(nameof(PartRow.StockQuantity), "Stok"),
            new LookUpColumnInfo(nameof(PartRow.SalePrice), "Fiyat") { FormatType = FormatType.Numeric, FormatString = "n2" });
        quantity.Properties.MinValue = 1;
        quantity.Properties.MaxValue = int.MaxValue;
        quantity.Properties.IsFloatValue = false;
        quantity.Properties.Mask.EditMask = "d";
        quantity.Value = 1;
        customer.EditValueChanged += (_, _) => { if (!_bindingSales) _checkoutRequestId = Guid.NewGuid(); };
        part.EditValueChanged += (_, _) => UpdateSalePrice();
        add.Click += (_, _) => AddCartLine();
        remove.Click += (_, _) =>
        {
            if (cartView.GetFocusedRow() is CartRow row)
            {
                _saleCart.Remove(row.PartId);
                _checkoutRequestId = Guid.NewGuid();
                RenderSaleCart();
            }
        };
        clear.Click += (_, _) =>
        {
            if (_saleCart.Items.Count == 0 || XtraMessageBox.Show(this, "Sepet temizlensin mi?", "Sepet", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                ClearSaleCart();
        };
        complete.Click += async (_, _) => await RunCatalogActionAsync(CompleteSaleAsync);
        refresh.Click += async (_, _) => await RunCatalogActionAsync(RefreshSalesDataAsync);
        details.Click += async (_, _) => await RunCatalogActionAsync(ViewSaleAsync);
        return new SalesControls(panel, cartGrid, cartView, historyGrid, historyView, customer, part, quantity, price, total);
    }
    private static void ConfigureLookup(LookUpEdit edit, string prompt, string display, string value, params LookUpColumnInfo[] columns)
    {
        edit.Properties.DisplayMember = display;
        edit.Properties.ValueMember = value;
        edit.Properties.Columns.Clear();
        edit.Properties.Columns.AddRange(columns);
        edit.Properties.NullText = prompt;
        edit.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        edit.Properties.PopupWidth = 520;
    }
    private async Task RefreshSalesDataAsync()
    {
        var ui = _salesUi!;
        var keepCustomer = ui.Customer.EditValue;
        var keepPart = ui.Part.EditValue;
        var customers = await _contactService.ListAsync(ContactKind.Customer, _catalogLifetime.Token);
        _saleParts = await _catalog.ListPartsAsync(_catalogLifetime.Token);
        var history = await _salesService.ListAsync(_catalogLifetime.Token);
        var revenue = await _salesService.TodayRevenueAsync(_catalogLifetime.Token);
        if (IsDisposed) return;
        _bindingSales = true;
        try
        {
            ui.Customer.Properties.DataSource = customers.ToList();
            ui.Customer.EditValue = keepCustomer is Guid c && customers.Any(x => x.Id == c) ? c : null;
            ui.Part.Properties.DataSource = _saleParts.ToList();
            ui.Part.EditValue = keepPart is Guid p && _saleParts.Any(x => x.Id == p) ? p : null;
        }
        finally { _bindingSales = false; }
        UpdateSalePrice();
        RenderSaleCart();
        ui.HistoryGrid.DataSource = history.ToList();
        ui.HistoryGrid.ForceInitialize();
        ui.HistoryView.PopulateColumns();
        SetColumn(ui.HistoryView, nameof(SaleSummary.Id), "Kimlik", false);
        SetColumn(ui.HistoryView, nameof(SaleSummary.OccurredAtUtc), "UTC", false);
        SetColumn(ui.HistoryView, nameof(SaleSummary.Number), "Satış No");
        SetColumn(ui.HistoryView, nameof(SaleSummary.CustomerName), "Müşteri");
        SetColumn(ui.HistoryView, nameof(SaleSummary.LocalTime), "Tarih / Saat");
        SetColumn(ui.HistoryView, nameof(SaleSummary.TotalAmount), "Toplam (TL)");
        FormatSalesMoney(ui.HistoryView, nameof(SaleSummary.TotalAmount));
        var date = ui.HistoryView.Columns[nameof(SaleSummary.LocalTime)];
        if (date is not null) { date.DisplayFormat.FormatType = FormatType.DateTime; date.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm:ss"; }
        ui.HistoryView.BestFitColumns();
        SetLabel("lblSalesValue", Money(revenue));
    }
    private void UpdateSalePrice()
    {
        if (_salesUi is not { } ui) return;
        var part = ui.Part.EditValue is Guid id ? _saleParts.SingleOrDefault(x => x.Id == id) : null;
        ui.Price.Text = part is null ? "—" : Money(part.SalePrice);
    }
    private void AddCartLine()
    {
        if (_salesUi is not { } ui || _catalogBusy) return;
        try
        {
            var part = ui.Part.EditValue is Guid id ? _saleParts.SingleOrDefault(x => x.Id == id) : null;
            if (part is null) throw new BusinessRuleException("Sepete eklenecek parçayı seçiniz.");
            if (!ui.Quantity.DoValidate() || ui.Quantity.Value < 1 || ui.Quantity.Value > int.MaxValue || ui.Quantity.Value != decimal.Truncate(ui.Quantity.Value))
                throw new BusinessRuleException("Miktar pozitif tam sayı olmalıdır.");
            _saleCart.Add(part, decimal.ToInt32(ui.Quantity.Value));
            _checkoutRequestId = Guid.NewGuid();
            RenderSaleCart();
        }
        catch (BusinessRuleException ex) { XtraMessageBox.Show(this, ex.Message, "Sepete eklenemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
    private void ClearSaleCart()
    {
        _saleCart.Clear();
        _checkoutRequestId = Guid.NewGuid();
        RenderSaleCart();
    }
    private void RenderSaleCart()
    {
        if (_salesUi is not { } ui) return;
        ui.CartGrid.DataSource = _saleCart.Items.ToList();
        ui.CartGrid.ForceInitialize();
        ui.CartView.PopulateColumns();
        SetColumn(ui.CartView, nameof(CartRow.PartId), "Kimlik", false);
        SetColumn(ui.CartView, nameof(CartRow.Code), "Parça Kodu");
        SetColumn(ui.CartView, nameof(CartRow.Name), "Parça Adı");
        SetColumn(ui.CartView, nameof(CartRow.Quantity), "Adet");
        SetColumn(ui.CartView, nameof(CartRow.UnitPrice), "Birim Fiyat (TL)");
        SetColumn(ui.CartView, nameof(CartRow.LineTotal), "Satır Toplamı (TL)");
        FormatSalesMoney(ui.CartView, nameof(CartRow.UnitPrice), nameof(CartRow.LineTotal));
        ui.CartView.BestFitColumns();
        ui.Total.Text = Money(_saleCart.Total);
    }
    private async Task CompleteSaleAsync()
    {
        var ui = _salesUi!;
        if (ui.Customer.EditValue is not Guid customerId) throw new BusinessRuleException("Müşteri seçiniz.");
        if (_saleCart.Items.Count == 0) throw new BusinessRuleException("Sepet boş. Önce parça ekleyiniz.");
        if (XtraMessageBox.Show(this, $"{ui.Customer.Text}\nToplam: {Money(_saleCart.Total)}\nSatış kaydedilsin mi?", "Satış onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var request = new CheckoutRequest(_checkoutRequestId, customerId, _saleCart.ToRequestLines());
        var result = await _salesService.CheckoutAsync(request, _catalogLifetime.Token);
        if (IsDisposed) return;
        ClearSaleCart();
        await RefreshSalesDataAsync();
        if (_catalogReady) await ReloadPartsAsync();
        if (_stockControls is not null) await ReloadStockAsync();
        if (!IsDisposed) XtraMessageBox.Show(this, $"Satış kaydedildi.\n{result.Number}\nToplam: {Money(result.TotalAmount)}", "MTK-GOS", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    private async Task ViewSaleAsync()
    {
        var ui = _salesUi!;
        if (ui.HistoryView.GetFocusedRow() is not SaleSummary sale) throw new BusinessRuleException("Geçmiş tablosundan bir satış seçiniz.");
        var rows = await _salesService.GetLinesAsync(sale.Id, _catalogLifetime.Token);
        if (IsDisposed) return;
        var text = sale.Number + "\n" + sale.CustomerName + "\n\n" +
            string.Join("\n", rows.Select(x => $"{x.PartCode} · {x.PartName}: {x.Quantity} × {Money(x.UnitPrice)} = {Money(x.LineTotal)}")) +
            "\n\nToplam: " + Money(sale.TotalAmount) + "\nEğitim amaçlı satış kaydıdır.";
        XtraMessageBox.Show(this, text, "Satış detayı", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    private static void FormatSalesMoney(GridView view, params string[] fields)
    {
        foreach (var field in fields)
        {
            var column = view.Columns[field];
            if (column is not null) { column.DisplayFormat.FormatType = FormatType.Numeric; column.DisplayFormat.FormatString = "n2"; }
        }
    }
    private sealed record SalesControls(PanelControl Panel, GridControl CartGrid, GridView CartView,
        GridControl HistoryGrid, GridView HistoryView, LookUpEdit Customer, LookUpEdit Part,
        SpinEdit Quantity, LabelControl Price, LabelControl Total);
}
