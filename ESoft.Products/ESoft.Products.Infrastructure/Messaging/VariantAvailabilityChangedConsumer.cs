using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Products.Application.Availability;
using ESoft.Products.Infrastructure.Availability;
using ESoft.Products.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Products.Infrastructure.Messaging;

public sealed class VariantAvailabilityChangedConsumer(
    ProductsDbContext dbContext,
    AvailabilityProjectionService projectionService,
    TimeProvider timeProvider) : IConsumer<VariantAvailabilityChanged>
{
    public async Task Consume(ConsumeContext<VariantAvailabilityChanged> context)
    {
        var message = context.Message;
        var projection = await dbContext.VariantAvailability
            .SingleOrDefaultAsync(item => item.VariantId == message.VariantId, context.CancellationToken);
        var update = projectionService.Project(
            message.VariantId,
            message.Sku,
            message.AvailabilityVersion,
            message.InStock,
            message.OccurredAtUtc,
            timeProvider.GetUtcNow(),
            projection?.SourceVersion);
        if (update is null)
            return;

        if (projection is null)
        {
            dbContext.VariantAvailability.Add(new VariantAvailabilityProjection(
                update.VariantId,
                update.NormalizedSku,
                update.Availability,
                update.SourceVersion,
                update.OccurredAtUtc,
                update.ReceivedAtUtc));
        }
        else
        {
            projection.Apply(update);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}
