namespace ESoft.Products.Application;

public interface ICatalogUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
