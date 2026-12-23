using System.Globalization;
using System.Security.Cryptography;
using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Infrastructure.Accounts;

internal static class PasswordStorage
{
    private const int Iterations = 600_000;
    internal static void Validate(string password)
    {
        if (password is null || password.Length is < 8 or > 128 || string.IsNullOrWhiteSpace(password))
            throw new BusinessRuleException("Şifre 8–128 karakter olmalı ve yalnızca boşluk içermemelidir.");
    }
    internal static string Hash(string password)
    {
        Validate(password);
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2-SHA256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
    internal static bool Verify(string password, string encoded)
    {
        if (password is null || password.Length > 128) return false;
        var parts = encoded.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2-SHA256" ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) || iterations != Iterations)
            return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            if (salt.Length != 16 || expected.Length != 32) return false;
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException) { return false; }
    }
}
