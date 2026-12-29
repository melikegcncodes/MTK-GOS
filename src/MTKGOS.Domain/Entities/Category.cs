using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Domain.Entities;

public sealed class Category : Entity
{
    public Guid Version { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    private Category() { }

    public Category(string name) => Rename(name);
    public void Rename(string name)
    {
        var text = name?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 60)
            throw new BusinessRuleException("Kategori adı 1–60 karakter olmalıdır.");
        Name = text; Version = Guid.NewGuid();
    }
}
