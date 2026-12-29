using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Contacts;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Data;

namespace MTKGOS.Infrastructure.Contacts;

public sealed class EfContactService(string databasePath) : IContactService
{
    private static IQueryable<BusinessContact> Query(InventoryDbContext db, ContactKind kind) => kind switch
    {
        ContactKind.Customer => db.Contacts.OfType<Customer>(),
        ContactKind.Supplier => db.Contacts.OfType<Supplier>(),
        _ => throw new BusinessRuleException("Geçersiz kayıt türü.")
    };

    public async Task<IReadOnlyList<ContactRow>> ListAsync(ContactKind kind, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        return await Query(db, kind).AsNoTracking().OrderBy(x => x.Code)
            .Select(x => new ContactRow(x.Id, x.Code, x.Name, x.Phone, x.Email, x.Version)).ToListAsync(token);
    }
    public async Task<Guid> CreateAsync(ContactKind kind, ContactInput input, CancellationToken token = default)
    {
        BusinessContact contact = kind switch
        {
            ContactKind.Customer => new Customer(input.Code, input.Name, input.Phone, input.Email),
            ContactKind.Supplier => new Supplier(input.Code, input.Name, input.Phone, input.Email),
            _ => throw new BusinessRuleException("Geçersiz kayıt türü.")
        };
        await using var db = InventoryDatabase.Open(databasePath);
        if (await Query(db, kind).AnyAsync(x => x.Code == contact.Code, token))
            throw new BusinessRuleException("Bu türde aynı kayıt kodu zaten var.");
        db.Contacts.Add(contact);
        await SaveAsync(db, token);
        return contact.Id;
    }
    public async Task UpdateAsync(ContactKind kind, Guid id, ContactInput input, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var contact = await Query(db, kind).SingleOrDefaultAsync(x => x.Id == id, token)
            ?? throw new BusinessRuleException("Kayıt bulunamadı. Listeyi yenileyiniz.");
        if (input.ExpectedVersion == Guid.Empty || input.ExpectedVersion != contact.Version)
            throw new BusinessRuleException("Kayıt siz düzenlerken değişmiş. Listeyi yenileyip tekrar seçiniz.");
        if (!string.Equals(contact.Code, input.Code?.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Mevcut kaydın kodu değiştirilemez.");
        contact.UpdateDetails(input.Name, input.Phone, input.Email);
        await SaveAsync(db, token);
    }
    public async Task DeleteAsync(ContactKind kind, Guid id, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var contact = await Query(db, kind).SingleOrDefaultAsync(x => x.Id == id, token)
            ?? throw new BusinessRuleException("Kayıt bulunamadı. Listeyi yenileyiniz.");
        if (kind == ContactKind.Customer && await db.Sales.AnyAsync(x => x.CustomerId == id, token))
            throw new BusinessRuleException("Satış geçmişi olan müşteri silinemez.");
        if (await db.StockMovements.AnyAsync(x => x.SupplierId == id, token))
            throw new BusinessRuleException("Stok girişine bağlı tedarikçi silinemez.");
        if (await db.UserAccounts.AnyAsync(x => x.CustomerId == id, token))
            throw new BusinessRuleException("Kullanıcı hesabına bağlı müşteri silinemez.");
        db.Contacts.Remove(contact);
        await SaveAsync(db, token);
    }
    private static async Task SaveAsync(InventoryDbContext db, CancellationToken token)
    {
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException)
        { throw new BusinessRuleException("Kayıt başka bir işlemde değişti. Listeyi yenileyiniz."); }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        { throw new BusinessRuleException("Yinelenen veya ilişkili kayıt nedeniyle işlem yapılamadı. Listeyi yenileyiniz."); }
    }
}
