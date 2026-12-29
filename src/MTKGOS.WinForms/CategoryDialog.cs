using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Catalog;
using MTKGOS.Domain.Exceptions;
using MTKGOS.WinForms.Accounts;

namespace MTKGOS.WinForms;

internal sealed class CategoryDialog : AccountWindowForm
{
    private readonly IPartCatalog _catalog;
    private readonly GridControl _grid = new() { Name = "grdCategories", Dock = DockStyle.Fill };
    private readonly TextEdit _name = new() { Name = "txtCategoryName", Dock = DockStyle.Fill };
    private readonly LabelControl _status = AccountFormStyle.Label("");
    private readonly CancellationTokenSource _lifetime = new();
    private CategoryRow? _selected;
    private bool _busy;
    internal CategoryDialog(IPartCatalog catalog)
    {
        _catalog = catalog; Text = "MTK-GOS · Kategoriler"; Name = "CategoryDialog";
        ClientSize = new Size(650, 480); MinimumSize = new Size(570, 400); StartPosition = FormStartPosition.CenterParent;
        BackColor = AccountFormStyle.Background;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(16), BackColor = BackColor };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        var view = new GridView(_grid); _grid.MainView = view; AccountFormStyle.Grid(view);
        AccountFormStyle.Edit(_name); _name.Properties.MaxLength = 60; _name.Properties.NullValuePrompt = "Kategori adı";
        var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4 };
        foreach (var text in new[] { "Yeni", "Kaydet", "Sil", "Yenile" })
        {
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            var button = AccountFormStyle.Button("btnCategory" + text, text, text == "Kaydet"); actions.Controls.Add(button);
            button.Click += async (_, _) =>
            {
                if (_busy) return;
                if (text == "Yeni") { _selected = null; _name.Text = ""; _name.Focus(); return; }
                await RunAsync(async () =>
                {
                    var selected = _selected; var name = _name.Text;
                    if (text == "Kaydet")
                    {
                        if (selected is null) await Task.Run(() => _catalog.CreateCategoryAsync(name, _lifetime.Token));
                        else await Task.Run(() => _catalog.RenameCategoryAsync(selected.Id, name, selected.Version, _lifetime.Token));
                    }
                    if (text == "Sil")
                    {
                        if (selected is null) throw new BusinessRuleException("Silinecek kategoriyi seçiniz.");
                        if (XtraMessageBox.Show(this, selected.Name + " silinsin mi?", "Kategori", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                        await Task.Run(() => _catalog.DeleteCategoryAsync(selected.Id, selected.Version, _lifetime.Token));
                    }
                    await ReloadAsync();
                });
            };
        }
        view.FocusedRowObjectChanged += (_, _) => { if (!_busy && view.GetFocusedRow() is CategoryRow row) { _selected = row; _name.Text = row.Name; } };
        view.RowClick += (_, e) => { if (!_busy && view.GetRow(e.RowHandle) is CategoryRow row) { _selected = row; _name.Text = row.Name; } };
        root.Controls.Add(_grid, 0, 0); root.Controls.Add(_name, 0, 1); root.Controls.Add(actions, 0, 2); root.Controls.Add(_status, 0, 3); Controls.Add(root);
        Shown += async (_, _) => await RunAsync(ReloadAsync);
        FormClosed += (_, _) => _lifetime.Cancel();
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
    }
    private async Task ReloadAsync()
    {
        var rows = await Task.Run(() => _catalog.ListCategoriesAsync(_lifetime.Token));
        if (IsDisposed) return;
        var view = (GridView)_grid.MainView; _grid.DataSource = rows; _grid.ForceInitialize(); view.PopulateColumns();
        view.Columns[nameof(CategoryRow.Id)].Visible = false; view.Columns[nameof(CategoryRow.Version)].Visible = false;
        view.Columns[nameof(CategoryRow.Name)].Caption = "Kategori Adı"; view.BestFitColumns();
        _selected = null; _name.Text = ""; _status.Text = $"{rows.Count} kategori. Ürüne bağlı kategori silinemez.";
    }
    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || IsDisposed) return; _busy = true; UseWaitCursor = true;
        try { await action(); }
        catch (BusinessRuleException ex) { if (!IsDisposed) _status.Text = ex.Message; }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception) { if (!IsDisposed) _status.Text = "İşlem tamamlanamadı. Listeyi yenileyip tekrar deneyiniz."; }
        finally { _busy = false; if (!IsDisposed) UseWaitCursor = false; }
    }
}
