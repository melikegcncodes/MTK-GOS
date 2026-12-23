using DevExpress.XtraEditors;
using MTKGOS.Infrastructure.Security;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private readonly AdminServices _adminServices;
    internal event EventHandler? SignOutRequested;

    private void InitializeSessionControls()
    {
        if (_adminServices.Session is not { } session) return;
        Shown += (_, _) =>
        {
            if (FindControl<PanelControl>("pnlNavigation") is not { } navigation) return;
            var signOut = new SimpleButton { Name = "btnSignOut", Text = "Oturumu Kapat", Dock = DockStyle.Bottom, Height = 38 };
            signOut.Click += (_, _) => { if (!_catalogBusy) SignOutRequested?.Invoke(this, EventArgs.Empty); };
            navigation.Controls.Add(signOut);
            StyleActionButton(signOut);
            signOut.BringToFront();
            if (FindControl<LabelControl>("lblApplicationFooter") is { } footer)
            {
                footer.Text = session.DisplayName + " · Admin\nMTK-GOS · v1.0";
                footer.AutoEllipsis = true;
            }
        };
    }
}
