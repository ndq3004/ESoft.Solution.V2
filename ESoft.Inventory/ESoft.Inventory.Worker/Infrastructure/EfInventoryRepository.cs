using System.Data;
using ESoft.Inventory.Worker.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Inventory.Worker.Infrastructure;

public sealed class EfInventoryRepository(InventoryDbContext db) : IInventoryRepository
{
    public async Task ReserveAsync(Guid orderId, IReadOnlyCollection<InventoryReservationLine> lines, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var existing = await db.Reservations.SingleOrDefaultAsync(x => x.OrderId == orderId, cancellationToken);
        if (existing is not null) { await transaction.CommitAsync(cancellationToken); return; }
        foreach (var line in lines)
        {
            var stock = await db.StockItems.SingleOrDefaultAsync(
                x => x.VariantId == line.VariantId,
                cancellationToken);
            if (stock is null) throw new KeyNotFoundException($"No stock item exists for SKU '{line.Sku}'.");
            if (stock.ProductId != line.ProductId || !StringComparer.Ordinal.Equals(stock.Sku, line.Sku))
                throw new InvalidOperationException(
                    $"Product, variant and SKU do not identify the same stock item for SKU '{line.Sku}'.");
            stock.Reserve(line.Quantity);
            db.Movements.Add(InventoryMovement.Create(stock.Id, orderId, InventoryMovementType.Reserved, line.Quantity));
        }
        db.Reservations.Add(new InventoryReservation(orderId, lines));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var reservation = await db.Reservations.Include(x => x.Lines).SingleOrDefaultAsync(x => x.OrderId == orderId, cancellationToken);
        if (reservation is null || reservation.Status == InventoryReservationStatus.Released) { await transaction.CommitAsync(cancellationToken); return; }
        foreach (var line in reservation.Lines)
        {
            var stock = await db.StockItems.SingleAsync(
                x => x.VariantId == line.VariantId &&
                     x.ProductId == line.ProductId &&
                     x.Sku == line.Sku,
                cancellationToken);
            stock.Release(line.Quantity);
            db.Movements.Add(InventoryMovement.Create(stock.Id, orderId, InventoryMovementType.Released, line.Quantity));
        }
        reservation.Release();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
