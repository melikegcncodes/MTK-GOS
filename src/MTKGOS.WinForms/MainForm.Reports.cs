using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.WinForms.Export;
using System.IO;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private SimpleButton? _pdfButton;

    private async Task ExportPdfReportAsync()
    {
        if (_catalogBusy) return;
        try { await RunDatabaseAsync(() => _adminServices.RequireAdministratorAsync(_catalogLifetime.Token)); }
        catch (OperationCanceledException) when (_catalogLifetime.IsCancellationRequested) { return; }
        catch (MTKGOS.Domain.Exceptions.BusinessRuleException ex)
        { if (!IsDisposed) XtraMessageBox.Show(this, ex.Message, "Yetki", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        catch (Exception)
        { if (!IsDisposed) XtraMessageBox.Show(this, "Oturum doğrulanamadı. Tekrar deneyiniz.", "PDF", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        if (IsDisposed) return;
        var captions = new Dictionary<string, string>
        {
            ["grdParts"] = "Parça Kataloğu", ["grdDashboardCritical"] = "Kritik Stok Listesi", ["grdStockMovements"] = "Stok Hareketleri",
            ["grdContacts"] = FindControl<LabelControl>("lblPageTitle")?.Text ?? "Kartlar",
            ["grdCompatibility"] = "Parça Araç Uyumluluğu", ["grdVehicles"] = "Araç Modelleri",
            ["grdSaleCart"] = "Satış Sepeti", ["grdSalesHistory"] = "Satış Geçmişi", ["grdAiStock"] = "Kritik Stok"
        };
        var targets = Descendants(this).OfType<GridControl>()
            .Where(g => g.Visible && g.MainView is GridView view && view.DataRowCount > 0 && captions.ContainsKey(g.Name)).ToList();
        if (targets.Count == 0)
        {
            XtraMessageBox.Show(this, "PDF almak için kayıt içeren bir tablo açınız.", "PDF raporu", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (targets.Count == 1) SaveReport(targets[0], captions[targets[0].Name]);
        else
        {
            var menu = new ContextMenuStrip();
            foreach (var grid in targets)
                menu.Items.Add(captions[grid.Name], null, (_, _) => SaveReport(grid, captions[grid.Name]));
            menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(_pdfButton!, new Point(0, _pdfButton!.Height));
        }
    }

    private void SaveReport(GridControl grid, string caption)
    {
        using var save = new SaveFileDialog
        {
            Title = caption + " PDF raporu", Filter = "PDF belgesi|*.pdf", DefaultExt = "pdf", AddExtension = true,
            OverwritePrompt = true, CheckPathExists = true, FileName = caption + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".pdf"
        };
        if (save.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            UseWaitCursor = true;
            PdfReportExporter.Export(grid, caption, save.FileName);
            XtraMessageBox.Show(this, "PDF kaydedildi:\n" + save.FileName, "PDF raporu", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (ArgumentException ex) { XtraMessageBox.Show(this, ex.Message, "PDF raporu", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        catch (Exception)
        { XtraMessageBox.Show(this, "PDF kaydedilemedi. Dosya başka programda açıksa kapatınız ve yazma izni olan bir klasör seçiniz.", "PDF raporu", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { UseWaitCursor = false; }
    }
}
