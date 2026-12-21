using DevExpress.Export;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPrinting;
using System.IO;

namespace MTKGOS.WinForms.Export;

public static class GridExportService
{
    // Yalnız açık tablonun görünür sütunları ve geçerli filtre/sıralaması aktarılır.
    public static void Export(GridControl grid, string caption, string applicationName, string path, bool pdf)
    {
        if (grid.MainView is not GridView view || view.DataRowCount == 0)
            throw new ArgumentException("Dışa aktarılacak tabloda kayıt bulunmuyor.");
        var extension = pdf ? ".pdf" : ".xlsx";
        if (!string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Dosya uzantısı {extension} olmalıdır.");
        path = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, ".mtkgos-export-" + Guid.NewGuid().ToString("N") + extension);
        var autoWidth = view.OptionsPrint.AutoWidth;
        try
        {
            if (pdf)
            {
                view.OptionsPrint.AutoWidth = true;
                using var printing = new PrintingSystem();
                using var link = new PrintableComponentLink(printing) { Component = grid, Landscape = true };
                using var titleFont = new Font("Arial", 12, FontStyle.Bold);
                using var detailFont = new Font("Arial", 9);
                link.CreateReportHeaderArea += (_, e) =>
                {
                    e.Graph.Font = titleFont;
                    e.Graph.DrawString(applicationName, Color.Black, new RectangleF(0, 0, e.Graph.ClientPageSize.Width, 24), BorderSide.None);
                    e.Graph.Font = detailFont;
                    e.Graph.DrawString($"{caption} • {DateTime.Now:dd.MM.yyyy HH:mm} • {view.DataRowCount} kayıt",
                        Color.Black, new RectangleF(0, 28, e.Graph.ClientPageSize.Width, 25), BorderSide.None);
                };
                link.CreateDocument();
                link.ExportToPdf(temporary);
            }
            else
            {
                var sheet = new string(caption.Where(c => !"[]:*?/\\".Contains(c)).ToArray());
                if (sheet.Length > 31) sheet = sheet[..31];
                grid.ExportToXlsx(temporary, new XlsxExportOptionsEx { ExportType = ExportType.DataAware, SheetName = sheet });
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            view.OptionsPrint.AutoWidth = autoWidth;
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
