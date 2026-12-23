using MTKGOS.Domain.Entities;

namespace MTKGOS.Application.Accounts;

public interface IAccountService
{
    Task InitializeAsync(CancellationToken token = default);
    Task<bool> NeedsAdministratorAsync(CancellationToken token = default);
    Task<UserSession> CreateAdministratorAsync(NewAccount input, CancellationToken token = default);
    Task<UserSession> RegisterAsync(NewAccount input, CancellationToken token = default);
    Task<UserSession> SignInAsync(string userName, string password, CancellationToken token = default);
    void SignOut(UserSession session);
}
public sealed record NewAccount(string UserName, string DisplayName, string Password);

// Sessions can only be issued by the infrastructure after a successful login.
public sealed class UserSession
{
    public Guid UserId { get; }
    public string UserName { get; }
    public string DisplayName { get; }
    public AccountRole Role { get; }
    public Guid? CustomerId { get; }
    internal Guid Token { get; } = Guid.NewGuid();
    internal UserSession(Guid userId, string userName, string displayName, AccountRole role, Guid? customerId)
    { UserId = userId; UserName = userName; DisplayName = displayName; Role = role; CustomerId = customerId; }
}
