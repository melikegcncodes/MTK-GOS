using DevExpress.LookAndFeel;
using MTKGOS.Application.Accounts;
using MTKGOS.Domain.Entities;
using MTKGOS.Infrastructure.Accounts;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Security;
using MTKGOS.Infrastructure.Shop;

namespace MTKGOS.WinForms.Accounts;

internal sealed class LoginApplicationContext : ApplicationContext
{
    private readonly string _databasePath;
    private readonly EfAccountService _accounts;
    private UserSession? _session;

    internal LoginApplicationContext(string? databasePath = null)
    {
        _databasePath = databasePath ?? InventoryDatabase.DefaultPath;
        _accounts = new EfAccountService(_databasePath);
        UserLookAndFeel.Default.SetSkinStyle("Office 2019 Black");
        ShowLogin();
    }
    private void SwitchTo(Form next)
    {
        var previous = MainForm;
        MainForm = next;
        next.Show();
        previous?.Close(); previous?.Dispose();
    }
    private void ShowLogin()
    {
        UserLookAndFeel.Default.SetSkinStyle("Office 2019 Black");
        var form = new LoginForm(_accounts);
        form.Authenticated += OpenWorkspace;
        SwitchTo(form);
    }
    private void OpenWorkspace(UserSession session)
    {
        _session = session;
        if (session.Role == AccountRole.Admin)
        {
            var form = new MainForm(new AppearanceStore(AppearanceStore.DefaultDirectory), _databasePath,
                new AdminServices(_databasePath, _accounts, session));
            form.SignOutRequested += (_, _) => Logout();
            SwitchTo(form);
        }
        else
        {
            var form = new ShopForm(new EfShopService(_databasePath, _accounts, session), session);
            form.SignOutRequested += (_, _) => Logout();
            SwitchTo(form);
        }
    }
    private void Logout()
    {
        if (_session is { } session) _accounts.SignOut(session);
        _session = null;
        ShowLogin();
    }
    protected override void ExitThreadCore()
    {
        if (_session is { } session) _accounts.SignOut(session);
        _session = null;
        base.ExitThreadCore();
    }
}
