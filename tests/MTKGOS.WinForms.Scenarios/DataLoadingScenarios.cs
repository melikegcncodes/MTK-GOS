using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Catalog;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.WinForms;

internal static class DataLoadingScenarios
{
    // Suppress only automatic startup; individual menu handlers use real SQLite.
    private sealed class TestForm(AppearanceStore store, string path) : MainForm(store, path, AccountTestData.Administrator(path))
    {
        protected override void OnShown(EventArgs e) => SetupUserFeatures();
    }

    private static void PumpUntil(Func<bool> ready)
    {
        var limit = DateTime.UtcNow.AddSeconds(30);
        while (!ready())
        {
            System.Windows.Forms.Application.DoEvents();
            if (DateTime.UtcNow > limit) throw new TimeoutException("Arayüz işlemi tamamlanmadı.");
            Thread.Sleep(1);
        }
        System.Windows.Forms.Application.DoEvents();
    }

    internal static void Run(Action<string, Action> test, Action<bool> check, string folder)
    {
        test("Veri yüklenirken arayüz yanıt verir; hızlı menü seçimlerinde son hedef açılır", () =>
        {
            using var form = new TestForm(new AppearanceStore(folder), Path.Combine(folder, "navigation.db"));
            form.Show();
            form.ShowDataPage(form.Controls.Find("pnlCatalog", true).OfType<PanelControl>().Single(), "Parça Kataloğu");
            var editor = form.Controls.Find("txtPartName", true).OfType<TextEdit>().Single();
            var menu = form.Controls.Find("btnParts", true).OfType<SimpleButton>().Single();
            bool Blocked(Control control)
            {
                var message = Message.Create(control.Handle, 0x100, (IntPtr)Keys.A, IntPtr.Zero);
                return System.Windows.Forms.Application.FilterMessage(ref message);
            }
            var uiThread = Environment.CurrentManagedThreadId;
            var workerThread = uiThread;
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var visited = new List<string>();
            var loading = form.RunNavigationAsync(async () =>
            {
                visited.Add("first");
                await form.RunDatabaseAsync(async () =>
                {
                    workerThread = Environment.CurrentManagedThreadId;
                    await release.Task;
                });
            });
            _ = form.RunNavigationAsync(() => { visited.Add("discarded"); return Task.CompletedTask; });
            _ = form.RunNavigationAsync(() =>
            {
                visited.Add("last");
                form.ShowDataPage(null, "Genel Bakış");
                return Task.CompletedTask;
            });
            var responded = false;
            form.BeginInvoke(() => responded = true);
            try
            {
                PumpUntil(() => responded);
                check(!loading.IsCompleted && visited.SequenceEqual(new[] { "first" }));
                check(Blocked(editor) && !Blocked(menu));
            }
            finally { release.TrySetResult(); }
            PumpUntil(() => loading.IsCompleted);
            loading.GetAwaiter().GetResult();
            check(workerThread != uiThread && visited.SequenceEqual(new[] { "first", "last" }));
            check(!Blocked(editor));
            form.Close();
        });

        test("Sayfaya dönüş yeni kayıtları okur; arama ve yenileme sütun düzenini korur", () =>
        {
            var path = Path.Combine(folder, "fresh-data.db");
            using var form = new TestForm(new AppearanceStore(folder), path);
            form.Show();
            var catalog = new EfPartCatalog(path);
            Task Navigate() => form.RunNavigationAsync(async () =>
            {
                var open = typeof(MainForm).GetMethod("OpenCatalogAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                await (Task)open.Invoke(form, null)!;
            });
            var first = Navigate(); PumpUntil(() => first.IsCompleted); first.GetAwaiter().GetResult();
            var grid = form.Controls.Find("grdParts", true).OfType<GridControl>().Single();
            var view = (GridView)grid.MainView;
            view.OptionsView.ColumnAutoWidth = false;
            var codeColumn = view.Columns[nameof(PartRow.Code)]; codeColumn.Width = 177;
            var write = form.RunDatabaseAsync(async () =>
            {
                var categories = await catalog.ListCategoriesAsync();
                return await catalog.CreateAsync(new PartInput("PERF-NEW", "Yeni parça", categories[0].Id, 42m, 3));
            });
            PumpUntil(() => write.IsCompleted); var id = write.GetAwaiter().GetResult();
            var again = Navigate(); PumpUntil(() => again.IsCompleted); again.GetAwaiter().GetResult();
            check(((IEnumerable<PartRow>)grid.DataSource).Any(x => x.Id == id));
            form.Controls.Find("searchParts", true).OfType<SearchControl>().Single().Text = "PERF-NEW";
            check(view.DataRowCount == 1 && ReferenceEquals(codeColumn, view.Columns[nameof(PartRow.Code)]) && codeColumn.Width == 177);
            form.Close();
        });

        test("Yükleme sırasında pencere kapanırsa bekleyen menü işlemi çalışmaz", () =>
        {
            using var form = new TestForm(new AppearanceStore(folder), Path.Combine(folder, "close.db"));
            form.Show();
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var ran = false;
            var loading = form.RunNavigationAsync(() => form.RunDatabaseAsync(async () => await release.Task));
            _ = form.RunNavigationAsync(() => { ran = true; return Task.CompletedTask; });
            form.Close(); release.TrySetResult();
            PumpUntil(() => loading.IsCompleted); loading.GetAwaiter().GetResult();
            check(!ran);
        });
    }
}
