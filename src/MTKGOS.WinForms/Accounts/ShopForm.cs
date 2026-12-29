using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using MTKGOS.Application.Accounts;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Sales;
using MTKGOS.Application.Shop;
using MTKGOS.Domain.Exceptions;

namespace MTKGOS.WinForms.Accounts;

internal sealed class ShopForm : AccountWindowForm
{
    private readonly IShopService _shop;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly SaleCart _cart = new();
    private readonly SearchControl _search = new() { Name = "searchProducts" };
    private readonly SpinEdit _quantity = new() { Name = "spinShopQuantity" };
    private readonly GridControl _products = new() { Name = "grdProducts", Dock = DockStyle.Fill };
    private readonly GridControl _cartGrid = new() { Name = "grdMyCart", Dock = DockStyle.Fill };
    private readonly GridControl _orders = new() { Name = "grdMyOrders", Dock = DockStyle.Fill };
    private readonly LabelControl _status = AccountFormStyle.Label("");
    private readonly LabelControl _total = AccountFormStyle.Label("Toplam: 0,00 TL", 15, true);
    private readonly SimpleButton _buy = AccountFormStyle.Button("btnPurchase", "Satın Al", true);
    private readonly SimpleButton _refresh = AccountFormStyle.Button("btnRefreshShop", "Yenile");
    private readonly SimpleButton _logout = AccountFormStyle.Button("btnShopSignOut", "Oturumu Kapat");
    private readonly HashSet<GridControl> _configured = [];
    private IReadOnlyList<ProductRow> _rows = [];
    private Guid _requestId = Guid.NewGuid();
    private bool _busy;
    internal bool IsBusy => _busy;
    internal event EventHandler? SignOutRequested;

    internal ShopForm(IShopService shop, UserSession session)
    {
        DevExpress.LookAndFeel.UserLookAndFeel.Default.SetSkinStyle("Office 2019 Black");
        _status.Name = "lblShopStatus";
        _shop = shop; Name = "ShopForm"; Text = "MTK-GOS · Ürünler ve Alışveriş";
        ClientSize = new Size(1160, 740); MinimumSize = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AccountFormStyle.Background;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(20), BackColor = AccountFormStyle.Background };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120)); header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        header.Controls.Add(AccountFormStyle.Label("MTK-GOS  ·  " + session.DisplayName + "\nKullanıcı hesabı · Ürünler ve satın alma", 14, true), 0, 0);
        header.Controls.Add(_refresh, 1, 0); header.Controls.Add(_logout, 2, 0);
        var tabs = new XtraTabControl { Name = "tabsShop", Dock = DockStyle.Fill };
        var shopping = new XtraTabPage { Text = "Ürünler ve Sepet", BackColor = AccountFormStyle.Background };
        var history = new XtraTabPage { Text = "Satın Aldıklarım", BackColor = AccountFormStyle.Background };
        tabs.TabPages.AddRange([shopping, history]);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = AccountFormStyle.Background, Padding = new Padding(8) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(0, 0, 12, 0) };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 48)); left.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); left.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        AccountFormStyle.Edit(_search); _search.Properties.NullValuePrompt = "Ürün adı, kod veya kategori ara…";
        left.Controls.Add(_search, 0, 0); left.Controls.Add(_products, 0, 1);
        var addRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3 };
        addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60)); addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110)); addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AccountFormStyle.Edit(_quantity); _quantity.Properties.MinValue = 1; _quantity.Properties.MaxValue = 999999;
        _quantity.Properties.IsFloatValue = false; _quantity.Properties.Mask.EditMask = "d"; _quantity.Value = 1;
        var add = AccountFormStyle.Button("btnShopAddToCart", "Sepete Ekle", true);
        addRow.Controls.Add(AccountFormStyle.Label("Adet"), 0, 0); addRow.Controls.Add(_quantity, 1, 0); addRow.Controls.Add(add, 2, 0);
        left.Controls.Add(addRow, 0, 2);
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 48)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 48)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 54)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        right.Controls.Add(AccountFormStyle.Label("Sepetim", 16, true), 0, 0); right.Controls.Add(_cartGrid, 0, 1);
        var removeRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        removeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); removeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var remove = AccountFormStyle.Button("btnShopRemove", "Seçileni Kaldır"); var clear = AccountFormStyle.Button("btnShopClear", "Sepeti Temizle");
        removeRow.Controls.Add(remove, 0, 0); removeRow.Controls.Add(clear, 1, 0);
        right.Controls.Add(removeRow, 0, 2); right.Controls.Add(_total, 0, 3); right.Controls.Add(_buy, 0, 4);
        body.Controls.Add(left, 0, 0); body.Controls.Add(right, 1, 0); shopping.Controls.Add(body);
        var orderLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8), BackColor = AccountFormStyle.Background };
        orderLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); orderLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        var details = AccountFormStyle.Button("btnMyOrderDetails", "Seçili Satın Almanın Detayları");
        orderLayout.Controls.Add(_orders, 0, 0); orderLayout.Controls.Add(details, 0, 1); history.Controls.Add(orderLayout);
        root.Controls.Add(header, 0, 0); root.Controls.Add(tabs, 0, 1); root.Controls.Add(_status, 0, 2); Controls.Add(root);
        foreach (var grid in new[] { _products, _cartGrid, _orders })
        { var view = new GridView(grid); grid.MainView = view; AccountFormStyle.Grid(view); }
        _search.EditValueChanged += (_, _) => FilterProducts();
        add.Click += (_, _) => EditCart(AddSelectedProduct);
        remove.Click += (_, _) => EditCart(() => { if (((GridView)_cartGrid.MainView).GetFocusedRow() is CartRow row) _cart.Remove(row.PartId); });
        clear.Click += (_, _) => EditCart(() => _cart.Clear());
        _buy.Click += async (_, _) => await RunAsync(PurchaseAsync);
        _refresh.Click += async (_, _) => await RunAsync(RefreshAsync);
        details.Click += async (_, _) => await RunAsync(ShowOrderDetailsAsync);
        _logout.Click += (_, _) =>
        {
            if (_busy) return;
            if (_cart.Items.Count > 0 && XtraMessageBox.Show(this, "Sepetiniz temizlenerek oturum kapatılacak. Devam edilsin mi?", "Oturumu Kapat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            SignOutRequested?.Invoke(this, EventArgs.Empty);
        };
        Shown += async (_, _) =>
        {
            foreach (var grid in new[] { _products, _cartGrid, _orders })
            {
                var view = (GridView)grid.MainView;
                view.RowHeight = (int)(32 * DeviceDpi / 96f);
                view.ColumnPanelRowHeight = (int)(36 * DeviceDpi / 96f);
            }
            await RunAsync(RefreshAsync);
        };
        FormClosed += (_, _) => { _lifetime.Cancel(); _cart.Clear(); };
        RenderCart();
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
    }
    private static string Money(decimal amount) => amount.ToString("N2", CultureInfo.GetCultureInfo("tr-TR")) + " TL";
    private void Bind<T>(GridControl grid, IReadOnlyList<T> rows, params (string Field, string Caption)[] columns)
    {
        var view = (GridView)grid.MainView;
        view.BeginUpdate();
        try
        {
            grid.DataSource = rows;
            if (_configured.Add(grid))
            {
                grid.ForceInitialize(); view.PopulateColumns();
                foreach (DevExpress.XtraGrid.Columns.GridColumn column in view.Columns)
                {
                    var definition = columns.FirstOrDefault(x => x.Field == column.FieldName);
                    column.Visible = definition.Field is not null;
                    if (definition.Field is not null) column.Caption = definition.Caption;
                    if (column.FieldName is "Price" or "UnitPrice" or "LineTotal" or "TotalAmount")
                    { column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric; column.DisplayFormat.FormatString = "n2"; }
                    if (column.FieldName == "LocalTime")
                    { column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime; column.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm"; }
                }
                view.BestFitMaxRowCount = 100; view.BestFitColumns();
            }
        }
        finally { view.EndUpdate(); }
    }
    private void FilterProducts()
    {
        var text = _search.Text.Trim();
        var visible = _rows.Where(x => text.Length == 0 || (x.Code + " " + x.Name + " " + x.Category).Contains(text, StringComparison.CurrentCultureIgnoreCase)).ToList();
        Bind(_products, visible, ("Code", "Ürün Kodu"), ("Name", "Ürün Adı"), ("Category", "Kategori"), ("Price", "Fiyat (TL)"), ("Stock", "Stok"));
    }
    private void RenderCart()
    {
        Bind(_cartGrid, _cart.Items, ("Code", "Ürün Kodu"), ("Name", "Ürün Adı"), ("Quantity", "Adet"), ("UnitPrice", "Birim Fiyat"), ("LineTotal", "Tutar (TL)"));
        _total.Text = "Toplam: " + Money(_cart.Total); _buy.Enabled = !_busy && _cart.Items.Count > 0;
    }
    private void EditCart(Action action)
    {
        if (_busy) return;
        try { action(); _requestId = Guid.NewGuid(); RenderCart(); _status.Text = "Sepet güncellendi."; }
        catch (BusinessRuleException ex) { _status.Text = ex.Message; }
    }
    private void AddSelectedProduct()
    {
        if (((GridView)_products.MainView).GetFocusedRow() is not ProductRow product)
            throw new BusinessRuleException("Önce listeden bir ürün seçiniz.");
        if (!_quantity.DoValidate() || _quantity.Value != decimal.Truncate(_quantity.Value))
            throw new BusinessRuleException("Adet pozitif bir tam sayı olmalıdır.");
        _cart.Add(new PartRow(product.Id, product.Code, product.Name, Guid.Empty, product.Category, product.Price, product.Stock, 0), decimal.ToInt32(_quantity.Value));
    }
    private async Task RefreshAsync()
    {
        var rows = await Task.Run(() => _shop.ListProductsAsync(_lifetime.Token));
        var orders = await Task.Run(() => _shop.ListMyOrdersAsync(_lifetime.Token));
        if (IsDisposed) return;
        _rows = rows; FilterProducts();
        Bind(_orders, orders, ("Number", "Satış No"), ("LocalTime", "Tarih / Saat"), ("TotalAmount", "Toplam (TL)"), ("Status", "Durum"), ("CancellationReason", "İptal Gerekçesi"));
        _status.Text = rows.Count == 0 ? "Henüz ürün eklenmemiş. Admin ürün ve stok ekleyebilir." : $"{rows.Count} ürün listeleniyor. Satın aldıklarınızı ayrı sekmeden görebilirsiniz.";
    }
    private async Task PurchaseAsync()
    {
        if (_cart.Items.Count == 0) throw new BusinessRuleException("Önce sepetinize ürün ekleyiniz.");
        if (XtraMessageBox.Show(this, "Sepet toplamı: " + Money(_cart.Total) + "\nSatın alma kaydı oluşturulsun mu?", "Satın Alma Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        { _status.Text = "Satın almaktan vazgeçildi; sepetiniz korundu."; return; }
        var requestId = _requestId; var lines = _cart.ToRequestLines();
        var result = await Task.Run(() => _shop.PurchaseAsync(requestId, lines, _lifetime.Token));
        if (IsDisposed) return;
        _cart.Clear(); _requestId = Guid.NewGuid(); RenderCart();
        var message = "Satın alma kaydedildi. Kayıt: " + result.Number + " · " + Money(result.TotalAmount);
        try { await RefreshAsync(); }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { return; }
        catch (Exception)
        {
            // Satış kalıcı olarak tamamlandı. Sonraki okuma hatası satın almayı
            // başarısız gösterip kullanıcıyı ikinci bir kayıt oluşturmaya yöneltmesin.
            message += " Listeler yenilenemedi; satın alma kaydı korundu. Yenile düğmesini kullanınız.";
        }
        if (!IsDisposed) _status.Text = message;
    }
    private async Task ShowOrderDetailsAsync()
    {
        if (((GridView)_orders.MainView).GetFocusedRow() is not SaleSummary order)
            throw new BusinessRuleException("Önce bir satın alma kaydı seçiniz.");
        var lines = await Task.Run(() => _shop.GetMyOrderLinesAsync(order.Id, _lifetime.Token));
        if (IsDisposed) return;
        using var dialog = new AccountWindowForm { Text = order.Number, ClientSize = new Size(760, 400), StartPosition = FormStartPosition.CenterParent };
        using var grid = new GridControl { Dock = DockStyle.Fill };
        grid.MainView = new GridView(grid); dialog.Controls.Add(grid);
        AccountFormStyle.Grid((GridView)grid.MainView);
        Bind(grid, lines, ("PartCode", "Ürün Kodu"), ("PartName", "Ürün Adı"), ("Quantity", "Adet"), ("UnitPrice", "Birim Fiyat"), ("LineTotal", "Toplam (TL)"));
        dialog.AutoScaleDimensions = new SizeF(96, 96); dialog.AutoScaleMode = AutoScaleMode.Dpi;
        dialog.Shown += (_, _) =>
        {
            ((GridView)grid.MainView).RowHeight = (int)(32 * dialog.DeviceDpi / 96f);
            ((GridView)grid.MainView).ColumnPanelRowHeight = (int)(36 * dialog.DeviceDpi / 96f);
        };
        dialog.ShowDialog(this); _configured.Remove(grid);
    }
    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || IsDisposed) return;
        _busy = true; UseWaitCursor = true; _buy.Enabled = _refresh.Enabled = _logout.Enabled = false;
        _status.Text = "İşleminiz yapılıyor…";
        try { await action(); }
        catch (BusinessRuleException ex) { if (!IsDisposed) _status.Text = ex.Message; }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception) { if (!IsDisposed) _status.Text = "İşlem tamamlanamadı. Bağlantıyı kontrol edip tekrar deneyiniz."; }
        finally
        {
            _busy = false;
            if (!IsDisposed) { UseWaitCursor = false; _refresh.Enabled = _logout.Enabled = true; _buy.Enabled = _cart.Items.Count > 0; }
        }
    }
}
