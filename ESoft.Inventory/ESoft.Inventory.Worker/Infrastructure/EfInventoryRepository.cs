using System.Data;
using ESoft.Inventory.Worker.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Inventory.Worker.Infrastructure;

public sealed class EfInventoryRepository(InventoryDbContext db) : IInventoryRepository
{
    public async Task ReserveAsync(Guid orderId, IReadOnlyCollection<InventoryReservationLine> lines, CancellationToken cancellationToken)
    {
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        var changedStock = new List<StockItem>();
        try
        {
            var existing = await db.Reservations.SingleOrDefaultAsync(x => x.OrderId == orderId, cancellationToken);
            if (existing is not null)
            {
                if (transaction is not null) await transaction.CommitAsync(cancellationToken);
                return;
            }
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
                changedStock.Add(stock);
                db.Movements.Add(InventoryMovement.Create(stock.Id, orderId, InventoryMovementType.Reserved, line.Quantity));
            }
            db.Reservations.Add(new InventoryReservation(orderId, lines));
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            if (transaction is not null)
                await transaction.RollbackAsync(CancellationToken.None);
            await DiscardChangesAsync(changedStock, reservation: null);
            throw;
        }
    }

    public async Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken)
    {
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        InventoryReservation? reservation = null;
        var changedStock = new List<StockItem>();
        try
        {
            reservation = await db.Reservations.Include(x => x.Lines).SingleOrDefaultAsync(x => x.OrderId == orderId, cancellationToken);
            if (reservation is null || reservation.Status == InventoryReservationStatus.Released)
            {
                if (transaction is not null) await transaction.CommitAsync(cancellationToken);
                return;
            }
            foreach (var line in reservation.Lines)
            {
                var stock = await db.StockItems.SingleAsync(
                    x => x.VariantId == line.VariantId &&
                         x.ProductId == line.ProductId &&
                         x.Sku == line.Sku,
                    cancellationToken);
                stock.Release(line.Quantity);
                changedStock.Add(stock);
                db.Movements.Add(InventoryMovement.Create(stock.Id, orderId, InventoryMovementType.Released, line.Quantity));
            }
            reservation.Release();
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            if (transaction is not null)
                await transaction.RollbackAsync(CancellationToken.None);
            await DiscardChangesAsync(changedStock, reservation);
            throw;
        }
    }

    private async Task DiscardChangesAsync(
        IReadOnlyCollection<StockItem> changedStock,
        InventoryReservation? reservation)
    {
        foreach (var entry in db.ChangeTracker.Entries().Where(entry =>
                     entry.State == EntityState.Added &&
                     entry.Entity is InventoryMovement or InventoryReservation or InventoryReservationLine))
            entry.State = EntityState.Detached;

        foreach (var stock in changedStock.DistinctBy(item => item.Id))
            await db.Entry(stock).ReloadAsync(CancellationToken.None);
        if (reservation is not null && db.Entry(reservation).State != EntityState.Detached)
            await db.Entry(reservation).ReloadAsync(CancellationToken.None);
    }
}
