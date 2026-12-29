using MTKGOS.Application.Accounts;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Application.Catalog;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.Application.Stock;
using MTKGOS.Infrastructure.Stock;
using MTKGOS.Application.Contacts;
using MTKGOS.Infrastructure.Contacts;
using MTKGOS.Application.Sales;
using MTKGOS.Infrastructure.Sales;
using MTKGOS.Application.Compatibility;
using MTKGOS.Infrastructure.Compatibility;

namespace MTKGOS.Infrastructure.Security;

public sealed class AdminServices
{
    private readonly Func<CancellationToken, Task> _authorize;
    public Task RequireAdministratorAsync(CancellationToken token = default) => _authorize(token);
    public UserSession? Session { get; }
    public IPartCatalog Catalog { get; }
    public IStockService Stock { get; }
    public IContactService Contacts { get; }
    public ISalesService Sales { get; }
    public ICompatibilityService Compatibility { get; }

    public AdminServices(string databasePath, Accounts.EfAccountService accounts, UserSession session)
        : this(databasePath, token => accounts.RequireSessionAsync(session, AccountRole.Admin, token)) { Session = session; }

    private AdminServices(string path, Func<CancellationToken, Task> authorize)
    {
        _authorize = authorize;
        Catalog = new AuthorizedCatalog(new EfPartCatalog(path), authorize);
        Stock = new AuthorizedStock(new EfStockService(path), authorize);
        Contacts = new AuthorizedContacts(new EfContactService(path), authorize);
        Sales = new AuthorizedSales(new EfSalesService(path), authorize);
        Compatibility = new AuthorizedCompatibility(new EfCompatibilityService(path), authorize);
    }

    public static AdminServices Locked(string databasePath) => new(databasePath,
        _ => throw new BusinessRuleException("Önce admin hesabıyla giriş yapınız."));

    private sealed class AuthorizedCatalog(IPartCatalog inner, Func<CancellationToken, Task> authorize) : IPartCatalog
    {
        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            await inner.InitializeAsync(cancellationToken);
        }
        public async Task<IReadOnlyList<CategoryRow>> ListCategoriesAsync(CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            return await inner.ListCategoriesAsync(cancellationToken);
        }
        public async Task<Guid> CreateCategoryAsync(string name, CancellationToken cancellationToken = default)
        { await authorize(cancellationToken); return await inner.CreateCategoryAsync(name, cancellationToken); }
        public async Task RenameCategoryAsync(Guid id, string name, Guid expectedVersion, CancellationToken cancellationToken = default)
        { await authorize(cancellationToken); await inner.RenameCategoryAsync(id, name, expectedVersion, cancellationToken); }
        public async Task DeleteCategoryAsync(Guid id, Guid expectedVersion, CancellationToken cancellationToken = default)
        { await authorize(cancellationToken); await inner.DeleteCategoryAsync(id, expectedVersion, cancellationToken); }
        public async Task<IReadOnlyList<PartRow>> ListPartsAsync(CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            return await inner.ListPartsAsync(cancellationToken);
        }
        public async Task<Guid> CreateAsync(PartInput input, CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            return await inner.CreateAsync(input, cancellationToken);
        }
        public async Task UpdateAsync(Guid id, PartInput input, CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            await inner.UpdateAsync(id, input, cancellationToken);
        }
        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            await inner.DeleteAsync(id, cancellationToken);
        }
    }

    private sealed class AuthorizedStock(IStockService inner, Func<CancellationToken, Task> authorize) : IStockService
    {
        public async Task<IReadOnlyList<StockMovementRow>> ListMovementsAsync(CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            return await inner.ListMovementsAsync(cancellationToken);
        }
        public async Task ReceiveAsync(Guid partId, int quantity, string reference, CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            await inner.ReceiveAsync(partId, quantity, reference, cancellationToken);
        }
        public async Task ReceiveFromSupplierAsync(Guid partId, int quantity, string reference, Guid supplierId, CancellationToken cancellationToken = default)
        { await authorize(cancellationToken); await inner.ReceiveFromSupplierAsync(partId, quantity, reference, supplierId, cancellationToken); }
        public async Task IssueAsync(Guid partId, int quantity, string reference, CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            await inner.IssueAsync(partId, quantity, reference, cancellationToken);
        }
        public async Task<int> CountTodayAsync(CancellationToken cancellationToken = default)
        {
            await authorize(cancellationToken);
            return await inner.CountTodayAsync(cancellationToken);
        }
    }

    private sealed class AuthorizedContacts(IContactService inner, Func<CancellationToken, Task> authorize) : IContactService
    {
        public async Task<IReadOnlyList<ContactRow>> ListAsync(ContactKind kind, CancellationToken token = default)
        {
            await authorize(token);
            return await inner.ListAsync(kind, token);
        }
        public async Task<Guid> CreateAsync(ContactKind kind, ContactInput input, CancellationToken token = default)
        {
            await authorize(token);
            return await inner.CreateAsync(kind, input, token);
        }
        public async Task UpdateAsync(ContactKind kind, Guid id, ContactInput input, CancellationToken token = default)
        {
            await authorize(token);
            await inner.UpdateAsync(kind, id, input, token);
        }
        public async Task DeleteAsync(ContactKind kind, Guid id, CancellationToken token = default)
        {
            await authorize(token);
            await inner.DeleteAsync(kind, id, token);
        }
    }

    private sealed class AuthorizedSales(ISalesService inner, Func<CancellationToken, Task> authorize) : ISalesService
    {
        public async Task<SaleSummary> CheckoutAsync(CheckoutRequest request, CancellationToken token = default)
        {
            await authorize(token);
            return await inner.CheckoutAsync(request, token);
        }
        public async Task<IReadOnlyList<SaleSummary>> ListAsync(CancellationToken token = default)
        {
            await authorize(token);
            return await inner.ListAsync(token);
        }
        public async Task<IReadOnlyList<SaleLineRow>> GetLinesAsync(Guid saleId, CancellationToken token = default)
        {
            await authorize(token);
            return await inner.GetLinesAsync(saleId, token);
        }
        public async Task CancelAsync(Guid saleId, string reason, Guid expectedVersion, CancellationToken token = default)
        { await authorize(token); await inner.CancelAsync(saleId, reason, expectedVersion, token); }
        public async Task<decimal> TodayRevenueAsync(CancellationToken token = default)
        {
            await authorize(token);
            return await inner.TodayRevenueAsync(token);
        }
    }

    private sealed class AuthorizedCompatibility(ICompatibilityService inner, Func<CancellationToken, Task> authorize) : ICompatibilityService
    {
        public async Task<IReadOnlyList<VehicleModelRow>> ListVehiclesAsync(CancellationToken token = default)
        {
            await authorize(token);
            return await inner.ListVehiclesAsync(token);
        }
        public async Task<Guid> CreateVehicleAsync(VehicleModelInput input, CancellationToken token = default)
        {
            await authorize(token);
            return await inner.CreateVehicleAsync(input, token);
        }
        public async Task UpdateVehicleAsync(Guid id, VehicleModelInput input, Guid expectedVersion, CancellationToken token = default)
        {
            await authorize(token);
            await inner.UpdateVehicleAsync(id, input, expectedVersion, token);
        }
        public async Task DeleteVehicleAsync(Guid id, Guid expectedVersion, CancellationToken token = default)
        {
            await authorize(token);
            await inner.DeleteVehicleAsync(id, expectedVersion, token);
        }
        public async Task<IReadOnlyList<CompatibilityRow>> ListLinksAsync(CompatibilityFilter? filter = null, CancellationToken token = default)
        {
            await authorize(token);
            return await inner.ListLinksAsync(filter, token);
        }
        public async Task<Guid> CreateLinkAsync(CompatibilityInput input, CancellationToken token = default)
        {
            await authorize(token);
            return await inner.CreateLinkAsync(input, token);
        }
        public async Task UpdateLinkAsync(Guid id, CompatibilityInput input, Guid expectedVersion, CancellationToken token = default)
        {
            await authorize(token);
            await inner.UpdateLinkAsync(id, input, expectedVersion, token);
        }
        public async Task DeleteLinkAsync(Guid id, Guid expectedVersion, CancellationToken token = default)
        {
            await authorize(token);
            await inner.DeleteLinkAsync(id, expectedVersion, token);
        }
    }
}
