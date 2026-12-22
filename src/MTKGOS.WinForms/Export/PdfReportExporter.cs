using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPrinting;
using System.IO;

namespace MTKGOS.WinForms.Export;

public static class PdfReportExporter
{
    // Görünür sütunları, geçerli filtreyi ve sıralamayı rapora taşır.
    public static void Export(GridControl grid, string caption, string path)
    {
        if (grid.MainView is not GridView view || view.DataRowCount == 0)
            throw new ArgumentException("Dışa aktarılacak tabloda kayıt bulunmuyor.");
        if (!string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Dosya uzantısı .pdf olmalıdır.");
        path = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, ".mtkgos-report-" + Guid.NewGuid().ToString("N") + ".pdf");
        var autoWidth = view.OptionsPrint.AutoWidth;
        try
        {
            view.OptionsPrint.AutoWidth = true;
            using var printing = new PrintingSystem();
            using var link = new PrintableComponentLink(printing) { Component = grid, Landscape = true, PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4 };
            using var titleFont = new Font("Arial", 13, FontStyle.Bold);
            using var detailFont = new Font("Arial", 10);
            link.CreateReportHeaderArea += (_, e) =>
            {
                e.Graph.Font = titleFont;
                // PrintingSystem ölçüleri 1/300 inçtir; font için yeterli satır yüksekliği ayrılır.
                e.Graph.DrawString("MTK-GOS - " + caption, Color.Black, new RectangleF(0, 0, e.Graph.ClientPageSize.Width, 70), BorderSide.None);
                e.Graph.Font = detailFont;
                e.Graph.DrawString($"{DateTime.Now:dd.MM.yyyy HH:mm} | {view.DataRowCount} kayıt | Geçerli tablo filtresi uygulanmıştır.",
                    Color.Black, new RectangleF(0, 80, e.Graph.ClientPageSize.Width, 60), BorderSide.None);
            };
            link.CreateDocument();
            link.ExportToPdf(temporary);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            view.OptionsPrint.AutoWidth = autoWidth;
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
