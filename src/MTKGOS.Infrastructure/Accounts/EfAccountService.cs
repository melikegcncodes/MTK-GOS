using System.Collections.Concurrent;
using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Accounts;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Data;

namespace MTKGOS.Infrastructure.Accounts;

public sealed class EfAccountService(string databasePath) : IAccountService
{
    private readonly ConcurrentDictionary<Guid, UserSession> _sessions = new();
    private readonly SemaphoreSlim _initializationGate = new(1, 1);
    private bool _initialized;
    private const string InvalidLogin = "Kullanıcı adı veya şifre hatalı. Çok sayıda deneme yaptıysanız bir dakika bekleyiniz.";

    public async Task InitializeAsync(CancellationToken token = default)
    {
        await _initializationGate.WaitAsync(token);
        try
        {
            if (_initialized) return;
            await using var db = InventoryDatabase.Open(databasePath);
            await db.Database.MigrateAsync(token);
            _initialized = true;
        }
        finally { _initializationGate.Release(); }
    }
    public async Task<bool> NeedsAdministratorAsync(CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        return !await db.UserAccounts.AnyAsync(token);
    }
    public Task<UserSession> CreateAdministratorAsync(NewAccount input, CancellationToken token = default)
        => CreateAsync(input, firstAdministrator: true, token);
    public Task<UserSession> RegisterAsync(NewAccount input, CancellationToken token = default)
        => CreateAsync(input, firstAdministrator: false, token);

    private async Task<UserSession> CreateAsync(NewAccount input, bool firstAdministrator, CancellationToken token)
    {
        var key = UserAccount.NormalizeUserName(input.UserName);
        PasswordStorage.Validate(input.Password);
        if (string.IsNullOrWhiteSpace(input.DisplayName) || input.DisplayName.Trim().Length > 100)
            throw new BusinessRuleException("Ad soyad 1–100 karakter olmalıdır.");
        // Password work runs before the short database transaction.
        var hash = PasswordStorage.Hash(input.Password);
        await using var db = InventoryDatabase.Open(databasePath);
        // SQLite opens an immediate transaction: two first launches cannot both
        // observe an empty account table and create administrators.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var hasAccount = await db.UserAccounts.AnyAsync(token);
        if (firstAdministrator && hasAccount)
            throw new BusinessRuleException("Admin hesabı zaten oluşturuldu. Giriş yapınız.");
        if (!firstAdministrator && !hasAccount)
            throw new BusinessRuleException("Önce ilk admin hesabı oluşturulmalıdır.");
        if (await db.UserAccounts.AnyAsync(x => x.UserNameKey == key, token))
            throw new BusinessRuleException("Bu kullanıcı adı kullanılıyor. Başka bir ad seçiniz.");
        Customer? customer = null;
        if (!firstAdministrator)
        {
            customer = new Customer("U-" + Guid.NewGuid().ToString("N"), input.DisplayName, "", "");
            db.Contacts.Add(customer);
        }
        // Registration never accepts a role or a caller-supplied customer id.
        var account = new UserAccount(input.UserName, input.DisplayName, hash,
            firstAdministrator ? AccountRole.Admin : AccountRole.User, customer?.Id);
        db.UserAccounts.Add(account);
        try
        {
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        { throw new BusinessRuleException("Hesap oluşturulamadı. Kullanıcı adı kullanılıyor olabilir; tekrar deneyiniz."); }
        return IssueSession(account);
    }

    public async Task<UserSession> SignInAsync(string userName, string password, CancellationToken token = default)
    {
        string key;
        try { key = UserAccount.NormalizeUserName(userName); }
        catch (BusinessRuleException) { throw new BusinessRuleException(InvalidLogin); }
        await using var db = InventoryDatabase.Open(databasePath);
        var account = await db.UserAccounts.SingleOrDefaultAsync(x => x.UserNameKey == key, token);
        if (account is null || !account.IsActive || account.LockedUntilUtc > DateTime.UtcNow)
            throw new BusinessRuleException(InvalidLogin);
        if (!PasswordStorage.Verify(password, account.PasswordHash))
        {
            account.RecordFailedLogin(DateTime.UtcNow);
            try { await db.SaveChangesAsync(token); }
            catch (DbUpdateConcurrencyException) { }
            throw new BusinessRuleException(InvalidLogin);
        }
        account.RecordSuccessfulLogin();
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException) { throw new BusinessRuleException("Başka bir giriş işlemi devam ediyor. Tekrar deneyiniz."); }
        return IssueSession(account);
    }
    private UserSession IssueSession(UserAccount account)
    {
        var session = new UserSession(account.Id, account.UserName, account.DisplayName, account.Role, account.CustomerId);
        _sessions[session.Token] = session;
        return session;
    }
    public void SignOut(UserSession session) => _sessions.TryRemove(session.Token, out _);

    public async Task<UserSession> RequireSessionAsync(UserSession session, AccountRole role, CancellationToken token = default)
    {
        if (!_sessions.TryGetValue(session.Token, out var active) || !ReferenceEquals(active, session))
            throw new BusinessRuleException("Oturum kapandı. Yeniden giriş yapınız.");
        await using var db = InventoryDatabase.Open(databasePath);
        var account = await db.UserAccounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == session.UserId, token);
        if (account is null || !account.IsActive || account.Role != role || account.Role != session.Role || account.CustomerId != session.CustomerId)
            throw new BusinessRuleException("Bu işlem için yetkiniz yok.");
        return session;
    }
}
