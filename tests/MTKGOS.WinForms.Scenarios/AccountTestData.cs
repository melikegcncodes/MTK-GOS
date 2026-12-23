using MTKGOS.Application.Accounts;
using MTKGOS.Infrastructure.Accounts;
using MTKGOS.Infrastructure.Security;

internal static class AccountTestData
{
    internal static AdminServices Administrator(string path) => Task.Run(async () =>
    {
        var accounts = new EfAccountService(path);
        await accounts.InitializeAsync();
        var session = await accounts.NeedsAdministratorAsync()
            ? await accounts.CreateAdministratorAsync(new NewAccount("test-admin", "Sentetik Yönetici", "Sentetik!Test123"))
            : await accounts.SignInAsync("test-admin", "Sentetik!Test123");
        return new AdminServices(path, accounts, session);
    }).GetAwaiter().GetResult();
}
