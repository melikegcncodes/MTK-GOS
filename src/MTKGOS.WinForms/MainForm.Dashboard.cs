using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Catalog;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private PanelControl? _dashboardPanel;
    private GridControl? _dashboardGrid;
    private void InitializeDashboard()
    {
        var content = FindControl<PanelControl>("pnlContent");
        if (content is null) return;
        _dashboardPanel = new PanelControl { Name = "pnlDashboardDetails", BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        _dashboardGrid = new GridControl { Name = "grdDashboardCritical", Dock = DockStyle.Fill };
        var view = new GridView(_dashboardGrid); _dashboardGrid.MainView = view;
        view.OptionsBehavior.Editable = false; view.OptionsView.ShowGroupPanel = false;
        ConfigureStockStatus(view);
        var title = new LabelControl { Text = "Kritik Stoklar · Kırmızı: tükendi / Sarı: kritik / Yeşil: yeterli", Dock = DockStyle.Top,
            Height = 38, AutoSizeMode = LabelAutoSizeMode.None, Padding = new Padding(8) };
        _dashboardPanel.Controls.Add(_dashboardGrid); _dashboardPanel.Controls.Add(title);
        content.Controls.Add(_dashboardPanel); _dashboardPanel.BringToFront();
        void LayoutDashboard()
        {
            var cards = new[] { "pnlPartsMetric", "pnlCriticalMetric", "pnlSalesMetric", "pnlMovementMetric" }
                .Select(n => FindControl<PanelControl>(n)).Where(x => x is not null).ToList();
            var top = cards.Count == 0 ? 150 : cards.Max(x => x!.Bottom) + 16;
            _dashboardPanel.Bounds = new Rectangle(16, top, Math.Max(1, content.ClientSize.Width - 32), Math.Max(1, content.ClientSize.Height - top - 16));
        }
        content.SizeChanged += (_, _) => LayoutDashboard(); LayoutDashboard();
    }
    private async Task RefreshDashboardAsync()
    {
        if (_dashboardGrid is null) return;
        await EnsureDatabaseReadyAsync();
        var parts = await RunDatabaseAsync(() => _catalog.ListPartsAsync(_catalogLifetime.Token));
        var revenue = await RunDatabaseAsync(() => _salesService.TodayRevenueAsync(_catalogLifetime.Token));
        var movements = await RunDatabaseAsync(() => _stockService.CountTodayAsync(_catalogLifetime.Token));
        if (IsDisposed) return;
        var view = (GridView)_dashboardGrid.MainView;
        UpdateGrid(_dashboardGrid, view, parts.Where(x => x.IsCritical).OrderBy(x => x.StockQuantity).ThenBy(x => x.Code).ToList(), () =>
        {
            foreach (DevExpress.XtraGrid.Columns.GridColumn c in view.Columns) c.Visible = false;
            SetColumn(view, nameof(PartRow.Code), "Parça Kodu"); SetColumn(view, nameof(PartRow.Name), "Parça Adı");
            SetColumn(view, nameof(PartRow.StockQuantity), "Stok"); SetColumn(view, nameof(PartRow.CriticalStockLevel), "Kritik Eşik");
            SetColumn(view, nameof(PartRow.StockStatus), "Durum");
            string[] order = [nameof(PartRow.Code), nameof(PartRow.Name), nameof(PartRow.StockQuantity), nameof(PartRow.CriticalStockLevel), nameof(PartRow.StockStatus)];
            for (var i = 0; i < order.Length; i++) view.Columns[order[i]].VisibleIndex = i;
        });
        SetLabel("lblPartsValue", parts.Count.ToString()); SetLabel("lblCriticalValue", parts.Count(x => x.IsCritical).ToString());
        SetLabel("lblSalesValue", Money(revenue)); SetLabel("lblMovementValue", movements.ToString());
        StyleGrid(view);
    }
    private static void ConfigureStockStatus(GridView view)
    {
        view.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0 || view.IsRowSelected(e.RowHandle) || view.GetRow(e.RowHandle) is not PartRow row) return;
            e.Appearance.BackColor = row.StockQuantity == 0 ? Color.FromArgb(88, 36, 51)
                : row.IsCritical ? Color.FromArgb(86, 66, 22) : Color.FromArgb(22, 66, 52);
            e.Appearance.ForeColor = Color.White; e.HighPriority = true;
        };
    }
}
