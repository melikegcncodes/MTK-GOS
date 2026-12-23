using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Domain.Entities;

public enum AccountRole { User = 1, Admin = 2 }

public sealed class UserAccount : Entity
{
    public string UserName { get; private set; } = "";
    public string UserNameKey { get; private set; } = "";
    public string DisplayName { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";
    public AccountRole Role { get; private set; }
    public Guid? CustomerId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int FailedAttempts { get; private set; }
    public DateTime? LockedUntilUtc { get; private set; }
    public Guid Version { get; private set; } = Guid.NewGuid();

    private UserAccount() { }
    public UserAccount(string userName, string displayName, string passwordHash, AccountRole role, Guid? customerId)
    {
        UserNameKey = NormalizeUserName(userName);
        UserName = userName.Trim();
        DisplayName = displayName?.Trim() ?? "";
        if (DisplayName.Length is < 1 or > 100) throw new BusinessRuleException("Ad soyad 1–100 karakter olmalıdır.");
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Parola özeti zorunludur.");
        if (role is not (AccountRole.Admin or AccountRole.User) || (role == AccountRole.User) != customerId.HasValue)
            throw new ArgumentException("Hesap rolü ve müşteri bağlantısı geçersiz.");
        PasswordHash = passwordHash; Role = role; CustomerId = customerId;
    }

    public static string NormalizeUserName(string value)
    {
        var name = value?.Trim() ?? "";
        if (name.Length is < 3 or > 40 || name.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-')))
            throw new BusinessRuleException("Kullanıcı adı 3–40 karakter olmalı; harf (a-z), rakam, nokta, alt çizgi veya tire içermelidir.");
        return name.ToUpperInvariant();
    }
    public void RecordFailedLogin(DateTime now)
    {
        if (LockedUntilUtc <= now) FailedAttempts = 0;
        FailedAttempts++;
        if (FailedAttempts >= 5) LockedUntilUtc = now.AddMinutes(1);
        Version = Guid.NewGuid();
    }
    public void RecordSuccessfulLogin()
    {
        FailedAttempts = 0; LockedUntilUtc = null; Version = Guid.NewGuid();
    }
}
