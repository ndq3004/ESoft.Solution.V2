namespace ESoft.Orders.Application;

public interface IOrderUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
