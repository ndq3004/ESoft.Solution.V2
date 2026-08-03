namespace ESoft.Products.Application;

public sealed record CatalogAuditEntry(
    string EntityType,
    Guid EntityId,
    string Action,
    string ActorId,
    Guid CorrelationId,
    long OldVersion,
    long NewVersion,
    DateTimeOffset OccurredAtUtc,
    IReadOnlyDictionary<string, object?> ChangeSummary);

public interface ICatalogAuditWriter
{
    Task AppendAsync(CatalogAuditEntry entry, CancellationToken cancellationToken);
}
