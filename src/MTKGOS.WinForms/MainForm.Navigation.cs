using DevExpress.XtraEditors;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private Func<Task>? _pendingNavigation;
    private bool _dataInputBlocked;

    // Changing Enabled on a whole DevExpress page cascades through every editor
    // and repaints them twice per load. Block input instead, leaving menus usable.
    private sealed class DataPageInputFilter(MainForm owner) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message message)
        {
            var input = message.Msg is >= 0x100 and <= 0x109 or >= 0x200 and <= 0x20E
                or >= 0x240 and <= 0x24F or 0x7B;
            if (!input || !owner._dataInputBlocked || owner.IsDisposed) return false;
            for (var control = Control.FromChildHandle(message.HWnd); control is not null; control = control.Parent)
                if (DataPageNames.Contains(control.Name)) return control.FindForm() == owner;
            return false;
        }
    }

    internal Task RunNavigationAsync(Func<Task> action)
    {
        if (IsDisposed || _catalogLifetime.IsCancellationRequested) return Task.CompletedTask;
        if (_catalogBusy)
        {
            // Keep the latest destination instead of losing clicks or starting
            // competing loads while a save or another page is still loading.
            _pendingNavigation = action;
            return Task.CompletedTask;
        }
        return RunCatalogActionAsync(action);
    }
    private static readonly string[] DataPageNames = ["pnlCatalog", "pnlStock", "pnlContacts", "pnlSales", "pnlCompatibility", "pnlAiAssistant", "pnlDashboardDetails"];

    internal void ShowDataPage(PanelControl? page, string title)
    {
        CancelAiIfLeaving(page);
        var content = FindControl<PanelControl>("pnlContent");
        content?.SuspendLayout();
        try
        {
            foreach (var name in DataPageNames)
            {
                var panel = FindControl<PanelControl>(name);
                if (panel is not null) panel.Visible = ReferenceEquals(panel, page);
            }
            if (_dashboardPanel is not null) _dashboardPanel.Visible = page is null;
            page?.BringToFront();
            SetLabel("lblPageTitle", title);
            UpdateNavigationSelection(page, title);
        }
        finally { content?.ResumeLayout(true); }
    }
    private void SetDataPageInputBlocked(bool blocked) => _dataInputBlocked = blocked;
}
