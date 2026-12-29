using MTKGOS.Domain.Entities;

namespace MTKGOS.Application.Contacts;

public interface IContactService
{
    Task<IReadOnlyList<ContactRow>> ListAsync(ContactKind kind, CancellationToken token = default);
    Task<Guid> CreateAsync(ContactKind kind, ContactInput input, CancellationToken token = default);
    Task UpdateAsync(ContactKind kind, Guid id, ContactInput input, CancellationToken token = default);
    Task DeleteAsync(ContactKind kind, Guid id, CancellationToken token = default);
}
public sealed record ContactInput(string Code, string Name, string Phone, string Email, Guid ExpectedVersion = default);
public sealed record ContactRow(Guid Id, string Code, string Name, string Phone, string Email, Guid Version = default);
