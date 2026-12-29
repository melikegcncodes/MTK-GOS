using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.Utils;
using MTKGOS.Application.Catalog;
using MTKGOS.Domain.Exceptions;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private readonly IPartCatalog _catalog;
    private readonly CancellationTokenSource _catalogLifetime = new();
    private CatalogControls? _catalogControls;
    private IReadOnlyList<PartRow> _allParts = [];
    private Guid? _selectedPartId;
    private Guid _selectedPartVersion;
    private bool _catalogBusy;
    private bool _rebindingParts;
    private bool _catalogReady;

    private void InitializeCatalog()
    {
        var inputFilter = new DataPageInputFilter(this);
        System.Windows.Forms.Application.AddMessageFilter(inputFilter);
        Disposed += (_, _) => System.Windows.Forms.Application.RemoveMessageFilter(inputFilter);
        // Kontroller adlarıyla bulunur: henüz tasarlanmamış ikinci gün ekranı derlemeyi bozmaz.
        // İş akışı, form görünür olduktan veya menüye tıklandıktan sonra başlar.
        var partsButton = FindControl<SimpleButton>("btnParts");
        if (partsButton is not null)
            partsButton.Click += async (_, _) => await RunNavigationAsync(OpenCatalogAsync);

        var dashboardButton = FindControl<SimpleButton>("btnDashboard");
        if (dashboardButton is not null)
            dashboardButton.Click += async (_, _) => await RunNavigationAsync(() =>
            { ShowDataPage(null, "Genel Bakış"); return RefreshDashboardAsync(); });

        Shown += async (_, _) =>
        {
            if (_adminServices.Session is not null && FindControl<GridControl>("grdParts") is not null)
                await RunCatalogActionAsync(async () => { await EnsureCatalogReadyAsync(); await RefreshDashboardAsync(); });
        };
        FormClosed += (_, _) => { _pendingNavigation = null; _catalogLifetime.Cancel(); };
    }

    private async Task OpenCatalogAsync()
    {
        var alreadyLoaded = _catalogReady;
        _catalogControls ??= BindCatalogControls();
        ShowDataPage(_catalogControls.Panel, "Parça Kataloğu");
        await EnsureCatalogReadyAsync();
        if (alreadyLoaded) await ReloadPartsAsync(); // Stok ekranından dönünce güncel miktarları gösterir.
    }

    private async Task EnsureCatalogReadyAsync()
    {
        if (_catalogReady) return;
        _catalogControls ??= BindCatalogControls();
        await EnsureDatabaseReadyAsync();
        var categories = await RunDatabaseAsync(() => _catalog.ListCategoriesAsync(_catalogLifetime.Token));
        if (IsDisposed) return;
        var ui = _catalogControls;
        ui.Category.Properties.DisplayMember = nameof(CategoryRow.Name);
        ui.Category.Properties.ValueMember = nameof(CategoryRow.Id);
        // Panel gizliyken otomatik sütunlar henüz oluşmayabilir.
        // Kullanıcıya yalnız kategori adını gösteren sütunu açıkça oluştururuz.
        ui.Category.Properties.Columns.Clear();
        ui.Category.Properties.Columns.Add(
            new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(CategoryRow.Name), "Kategori"));
        ui.Category.Properties.DataSource = categories.ToList();
        ui.Category.Properties.NullText = "Kategori seçiniz";
        ui.Category.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        await ReloadPartsAsync();
        _catalogReady = true;
    }

    private CatalogControls BindCatalogControls()
    {
        var missing = new List<string>();
        T Need<T>(string name) where T : Control => NeedControl<T>(name, missing);
        var panel = Need<PanelControl>("pnlCatalog");
        var grid = Need<GridControl>("grdParts");
        var search = Need<SearchControl>("searchParts");
        var code = Need<TextEdit>("txtPartCode");
        var name = Need<TextEdit>("txtPartName");
        var category = Need<LookUpEdit>("lookUpCategory");
        var price = Need<SpinEdit>("spinSalePrice");
        var critical = Need<SpinEdit>("spinCriticalStock");
        var newButton = Need<SimpleButton>("btnNewPart");
        var save = Need<SimpleButton>("btnSavePart");
        var delete = Need<SimpleButton>("btnDeletePart");
        var refresh = Need<SimpleButton>("btnRefreshParts");
        if (missing.Count > 0)
            throw new BusinessRuleException("İkinci gün tasarımında şu kontroller eksik veya (Name) değeri farklı:\n\n" + string.Join("\n", missing));
        if (grid.MainView is not GridView view)
            throw new BusinessRuleException("grdParts için ana görünüm GridView olmalıdır.");

        ConfigureStockStatus(view);
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsCustomization.AllowGroup = false;
        price.Properties.MinValue = 0;
        price.Properties.MaxValue = 999_999_999.99m;
        price.Properties.IsFloatValue = true;
        price.Properties.Mask.EditMask = "n2";
        price.Properties.Mask.UseMaskAsDisplayFormat = true;
        critical.Properties.MinValue = 0;
        critical.Properties.MaxValue = int.MaxValue;
        critical.Properties.IsFloatValue = false;
        critical.Properties.Mask.EditMask = "d";
        code.Properties.MaxLength = 50;
        name.Properties.MaxLength = 150;

        var categoriesButton = new SimpleButton { Name = "btnManageCategories", Text = "Kategoriler", Dock = DockStyle.Right, Width = (int)(140 * DeviceDpi / 96f) };
        refresh.Parent!.Controls.Add(categoriesButton);
        StyleActionButton(categoriesButton);
        categoriesButton.Click += async (_, _) => await RunCatalogActionAsync(async () =>
        {
            using var dialog = new CategoryDialog(_catalog);
            dialog.ShowDialog(this);
            var rows = await RunDatabaseAsync(() => _catalog.ListCategoriesAsync(_catalogLifetime.Token));
            if (!IsDisposed) { category.Properties.DataSource = rows.ToList(); await ReloadPartsAsync(); }
        });
        newButton.Click += (_, _) => ClearPartEditor();
        save.Click += async (_, _) => await RunCatalogActionAsync(SavePartAsync);
        delete.Click += async (_, _) => await RunCatalogActionAsync(DeletePartAsync);
        refresh.Click += async (_, _) => await RunCatalogActionAsync(() => ReloadPartsAsync());
        search.EditValueChanged += (_, _) => ApplyPartFilter();
        view.FocusedRowObjectChanged += (_, _) =>
        {
            if (!_rebindingParts && view.IsDataRow(view.FocusedRowHandle) && view.GetFocusedRow() is PartRow row)
                FillPartEditor(row);
        };
        // Yeni kayıt formu açıkken odaktaki ilk satıra tekrar tıklama da seçimi doldursun.
        view.RowClick += (_, e) =>
        {
            if (!_rebindingParts && view.IsDataRow(e.RowHandle) && view.GetRow(e.RowHandle) is PartRow row)
                FillPartEditor(row);
        };
        return new CatalogControls(panel, grid, view, search, code, name, category, price, critical, save, delete);
    }

    private async Task ReloadPartsAsync(Guid? selectId = null)
    {
        _allParts = await RunDatabaseAsync(() => _catalog.ListPartsAsync(_catalogLifetime.Token));
        if (IsDisposed) return;
        ApplyPartFilter();
        SetLabel("lblPartsValue", _allParts.Count.ToString(CultureInfo.CurrentCulture));
        SetLabel("lblCriticalValue", _allParts.Count(x => x.IsCritical).ToString(CultureInfo.CurrentCulture));
        var today = await RunDatabaseAsync(() => _stockService.CountTodayAsync(_catalogLifetime.Token));
        if (IsDisposed) return;
        SetLabel("lblMovementValue", today.ToString(CultureInfo.CurrentCulture));
        var revenue = await RunDatabaseAsync(() => _salesService.TodayRevenueAsync(_catalogLifetime.Token));
        if (IsDisposed) return;
        SetLabel("lblSalesValue", revenue.ToString("C2", CultureInfo.GetCultureInfo("tr-TR")));
        if (selectId is Guid id)
        {
            var row = _allParts.SingleOrDefault(x => x.Id == id);
            if (row is not null)
            {
                _catalogControls!.View.FocusedRowHandle = _catalogControls.View.LocateByValue(nameof(PartRow.Id), id);
                FillPartEditor(row);
            }
        }
    }

    private void ApplyPartFilter()
    {
        if (_catalogControls is not { } ui) return;
        var text = ui.Search.Text.Trim();
        _rebindingParts = true;
        try
        {
            // Küçük ders kataloğunda arama bellekte yapılır; kullanıcı girdisi SQL'e eklenmez.
            UpdateGrid(ui.Grid, ui.View, _allParts.Where(x => text.Length == 0 ||
                x.Code.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                x.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                x.CategoryName.Contains(text, StringComparison.CurrentCultureIgnoreCase)).ToList(), () =>
            {
                SetColumn(ui.View, nameof(PartRow.Version), "Sürüm", false);
                SetColumn(ui.View, nameof(PartRow.StockStatus), "Stok Durumu");
                SetColumn(ui.View, nameof(PartRow.Id), "Kimlik", false);
                SetColumn(ui.View, nameof(PartRow.CategoryId), "Kategori kimliği", false);
                SetColumn(ui.View, nameof(PartRow.Code), "Parça Kodu");
                SetColumn(ui.View, nameof(PartRow.Name), "Parça Adı");
                SetColumn(ui.View, nameof(PartRow.CategoryName), "Kategori");
                SetColumn(ui.View, nameof(PartRow.SalePrice), "Satış Fiyatı");
                SetColumn(ui.View, nameof(PartRow.StockQuantity), "Stok");
                SetColumn(ui.View, nameof(PartRow.CriticalStockLevel), "Kritik Eşik");
                SetColumn(ui.View, nameof(PartRow.IsCritical), "Kritik mi?");
                var priceColumn = ui.View.Columns[nameof(PartRow.SalePrice)];
                if (priceColumn is not null)
                {
                    priceColumn.DisplayFormat.FormatType = FormatType.Numeric;
                    priceColumn.DisplayFormat.FormatString = "n2";
                }
            });
        }
        finally { _rebindingParts = false; }
        ClearPartEditor();
    }

    private void ClearPartEditor()
    {
        if (_catalogControls is not { } ui) return;
        _selectedPartId = null;
        ui.Code.Properties.ReadOnly = false;
        ui.Code.Text = string.Empty;
        ui.Name.Text = string.Empty;
        ui.Category.EditValue = null;
        ui.Price.Value = 0;
        ui.Critical.Value = 0;
        ui.Save.Text = "Kaydet";
        ui.Delete.Enabled = false;
    }

    private void FillPartEditor(PartRow row)
    {
        var ui = _catalogControls!;
        _selectedPartId = row.Id;
        _selectedPartVersion = row.Version;
        ui.Code.Text = row.Code;
        ui.Code.Properties.ReadOnly = true;
        ui.Name.Text = row.Name;
        ui.Category.EditValue = row.CategoryId;
        ui.Price.Value = row.SalePrice;
        ui.Critical.Value = row.CriticalStockLevel;
        ui.Save.Text = "Güncelle";
        ui.Delete.Enabled = true;
    }

    private async Task SavePartAsync()
    {
        var ui = _catalogControls!;
        // Editör odak kaybetmeden tıklansa da kullanıcının son yazdığı değer okunur.
        if (!ui.Price.DoValidate() || !ui.Critical.DoValidate())
            throw new BusinessRuleException("Fiyat ve kritik eşik için geçerli sayılar giriniz.");
        if (ui.Category.EditValue is not Guid categoryId)
            throw new BusinessRuleException("Bir kategori seçiniz.");
        if (ui.Critical.Value != decimal.Truncate(ui.Critical.Value))
            throw new BusinessRuleException("Kritik stok eşiği tam sayı olmalıdır.");
        var input = new PartInput(ui.Code.Text, ui.Name.Text, categoryId, ui.Price.Value, decimal.ToInt32(ui.Critical.Value));
        Guid id;
        if (_selectedPartId is Guid existing)
        {
            await RunDatabaseAsync(() => _catalog.UpdateAsync(existing, input with { ExpectedVersion = _selectedPartVersion }, _catalogLifetime.Token));
            id = existing;
        }
        else id = await RunDatabaseAsync(() => _catalog.CreateAsync(input, _catalogLifetime.Token));
        if (IsDisposed) return;
        ui.Search.EditValue = string.Empty;
        await ReloadPartsAsync(id);
        if (!IsDisposed) XtraMessageBox.Show(this, "Parça kaydedildi.", "MTK-GOS", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task DeletePartAsync()
    {
        if (_selectedPartId is not Guid id)
            throw new BusinessRuleException("Önce listeden silinecek parçayı seçiniz.");
        if (XtraMessageBox.Show(this, "Seçili parçayı silmek istiyor musunuz?", "Silme onayı",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunDatabaseAsync(() => _catalog.DeleteAsync(id, _catalogLifetime.Token));
        await ReloadPartsAsync();
    }

    private async Task RunCatalogActionAsync(Func<Task> action)
    {
        if (_catalogBusy || IsDisposed) return;
        _catalogBusy = true;
        try
        {
            UseWaitCursor = true;
            SetDataPageInputBlocked(true);
            await action();
        }
        catch (OperationCanceledException) when (_catalogLifetime.IsCancellationRequested) { }
        catch (BusinessRuleException ex)
        {
            if (!IsDisposed) XtraMessageBox.Show(this, ex.Message, "İşlem yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception)
        {
            if (!IsDisposed) XtraMessageBox.Show(this,
                "Veritabanı işlemi tamamlanamadı. Dosya erişimini kontrol edip tekrar deneyiniz. Sorun sürerse bu adımı bildiriniz.",
                "Veri erişim hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _catalogBusy = false;
            if (!IsDisposed)
            {
                UseWaitCursor = false;
                SetDataPageInputBlocked(false);
            }
            if (!IsDisposed && !_catalogLifetime.IsCancellationRequested && _pendingNavigation is { } next)
            {
                _pendingNavigation = null;
                await RunNavigationAsync(next);
            }
        }
    }

    private T NeedControl<T>(string name, List<string> missing) where T : Control
    {
        var control = FindControl<T>(name);
        if (control is null) missing.Add($"{name} ({typeof(T).Name})");
        return control!;
    }
    private T? FindControl<T>(string name) where T : Control => Controls.Find(name, true).OfType<T>().FirstOrDefault();
    private void SetLabel(string name, string text)
    {
        var label = FindControl<LabelControl>(name);
        if (label is not null) label.Text = text;
    }
    private static void SetColumn(GridView view, string field, string caption, bool visible = true)
    {
        var column = view.Columns[field];
        if (column is not null) { column.Caption = caption; column.Visible = visible; }
    }

    private sealed record CatalogControls(PanelControl Panel, GridControl Grid, GridView View,
        SearchControl Search, TextEdit Code, TextEdit Name, LookUpEdit Category, SpinEdit Price,
        SpinEdit Critical, SimpleButton Save, SimpleButton Delete);
}
