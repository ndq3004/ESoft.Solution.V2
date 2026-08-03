namespace ESoft.Products.Domain;

public enum ProductLifecycle
{
    Draft,
    Published,
    Unpublished,
    Archived
}

public sealed record PublishabilityViolation(string Code, string Message);

public sealed class CatalogValidationException(IReadOnlyCollection<PublishabilityViolation> violations)
    : InvalidOperationException("Catalog validation failed.")
{
    public IReadOnlyCollection<PublishabilityViolation> Violations { get; } = violations;
}

public sealed class CatalogConflictException(string code, string message)
    : InvalidOperationException(message)
{
    public string Code { get; } = code;
}
