using System.Text.Json;
using ESoft.Products.Application;
using ESoft.Products.Infrastructure.Persistence;

namespace ESoft.Products.Infrastructure.Auditing;

public sealed class EfCatalogAuditWriter(ProductsDbContext dbContext) : ICatalogAuditWriter
{
    public Task AppendAsync(CatalogAuditEntry entry, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        dbContext.CatalogAudit.Add(new CatalogAuditRecord(
            Guid.NewGuid(),
            entry.EntityType,
            entry.EntityId,
            entry.Action,
            entry.ActorId,
            JsonSerializer.Serialize(new
            {
                entry.CorrelationId,
                entry.OldVersion,
                entry.NewVersion,
                Changes = entry.ChangeSummary
            }),
            entry.OccurredAtUtc));
        return Task.CompletedTask;
    }
}
