using System.Net.Mail;
using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Domain.Entities;

public enum ContactKind { Customer = 1, Supplier = 2 }

// Müşteri ve tedarikçinin ortak bilgileri tek yerde doğrulanır.
public abstract class BusinessContact : Entity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public abstract void ValidateOperation(StockMovementType operation);
    public Guid Version { get; private set; } = Guid.NewGuid();

    protected BusinessContact() { }
    protected BusinessContact(string code, string name, string phone, string email)
    {
        var value = code?.Trim();
        if (string.IsNullOrEmpty(value) || value.Length > 50)
            throw new BusinessRuleException("Kayıt kodu zorunludur ve en fazla 50 karakter olabilir.");
        Code = value.ToUpperInvariant();
        UpdateDetails(name, phone, email);
    }

    public void UpdateDetails(string name, string phone, string email)
    {
        var validName = name?.Trim();
        var validPhone = phone?.Trim() ?? string.Empty;
        var validEmail = email?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(validName) || validName.Length > 150)
            throw new BusinessRuleException("Ad / unvan zorunludur ve en fazla 150 karakter olabilir.");
        if (validPhone.Length > 30)
            throw new BusinessRuleException("Telefon en fazla 30 karakter olabilir.");
        if (validEmail.Length > 120 || (validEmail.Length > 0 &&
            (!MailAddress.TryCreate(validEmail, out var address) ||
             !string.Equals(address.Address, validEmail, StringComparison.OrdinalIgnoreCase))))
            throw new BusinessRuleException("Geçerli bir e-posta adresi giriniz veya alanı boş bırakınız.");
        Name = validName;
        Phone = validPhone;
        Email = validEmail;
        Version = Guid.NewGuid();
    }
}

public sealed class Customer : BusinessContact
{
    public override void ValidateOperation(StockMovementType operation)
    { if (operation != StockMovementType.Sale) throw new BusinessRuleException("Müşteri yalnız satış işlemine bağlanabilir."); }
    private Customer() { }
    public Customer(string code, string name, string phone, string email) : base(code, name, phone, email) { }
}

public sealed class Supplier : BusinessContact
{
    public override void ValidateOperation(StockMovementType operation)
    { if (operation != StockMovementType.Receipt) throw new BusinessRuleException("Tedarikçi yalnız stok girişine bağlanabilir."); }
    private Supplier() { }
    public Supplier(string code, string name, string phone, string email) : base(code, name, phone, email) { }
}
