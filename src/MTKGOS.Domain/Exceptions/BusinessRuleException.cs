namespace MTKGOS.Domain.Exceptions;

// Arayüz, bu hatayı yakalayarak kullanıcıya anlaşılır bir uyarı gösterecek.
public sealed class BusinessRuleException(string message) : Exception(message);
