using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private Task? _databaseReady;
    private readonly HashSet<GridView> _configuredDataViews = [];

    // SQLite's async APIs still execute disk work synchronously. Only service work
    // runs here: each service creates its own DbContext and never touches controls.
    internal Task RunDatabaseAsync(Func<Task> operation) => Task.Run(operation, _catalogLifetime.Token);
    internal Task<T> RunDatabaseAsync<T>(Func<Task<T>> operation) => Task.Run(operation, _catalogLifetime.Token);

    private async Task EnsureDatabaseReadyAsync()
    {
        var initialization = _databaseReady ??= RunDatabaseAsync(() => _catalog.InitializeAsync(_catalogLifetime.Token));
        try { await initialization; }
        catch
        {
            // A failed initialization can be retried; successful migrations run once.
            if (ReferenceEquals(_databaseReady, initialization)) _databaseReady = null;
            throw;
        }
    }

    private void UpdateGrid(GridControl grid, GridView view, object rows, Action configureColumns)
    {
        view.BeginUpdate();
        try
        {
            grid.DataSource = rows;
            if (!_configuredDataViews.Contains(view))
            {
                grid.ForceInitialize();
                view.PopulateColumns();
                configureColumns();
                view.BestFitMaxRowCount = 100;
                view.BestFitColumns();
                _configuredDataViews.Add(view);
            }
            ConfigureStockStatus(view);
        }
        finally { view.EndUpdate(); }
    }
}
