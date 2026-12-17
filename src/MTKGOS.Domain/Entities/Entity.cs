namespace MTKGOS.Domain.Entities;

// Ortak kimlik temel sınıfta tutulur; her nesneye ayrı bir kimlik verilir.
public abstract class Entity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
}
