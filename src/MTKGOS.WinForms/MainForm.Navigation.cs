using DevExpress.XtraEditors;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private static readonly string[] DataPageNames = ["pnlCatalog", "pnlStock", "pnlContacts", "pnlSales", "pnlCompatibility"];

    private void ShowDataPage(PanelControl? page, string title)
    {
        foreach (var name in DataPageNames)
        {
            var panel = FindControl<PanelControl>(name);
            if (panel is not null) panel.Visible = ReferenceEquals(panel, page);
        }
        page?.BringToFront();
        SetLabel("lblPageTitle", title);
    }
    private void SetDataPagesEnabled(bool enabled)
    {
        foreach (var name in DataPageNames)
        {
            var panel = FindControl<PanelControl>(name);
            if (panel is not null) panel.Enabled = enabled;
        }
    }
}
