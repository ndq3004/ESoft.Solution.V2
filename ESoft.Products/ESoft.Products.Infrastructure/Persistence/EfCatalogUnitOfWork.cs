using ESoft.Products.Application;
using ESoft.Products.Application.Products;
using ESoft.Products.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class EfCatalogUnitOfWork(ProductsDbContext dbContext) : ICatalogUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsProductCommandReceiptUniqueConstraint(exception))
        {
            throw new CatalogCommandReceiptUniqueException(exception);
        }
        catch (DbUpdateException exception) when (IsNormalizedSkuUniqueConstraint(exception))
        {
            throw new CatalogConflictException(
                "PRODUCT_SKU_GLOBAL_DUPLICATE",
                "The normalized SKU is already assigned to another Variant.");
        }
    }

    private static bool IsProductCommandReceiptUniqueConstraint(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current.Message.Contains(
                    "IX_ProductCommandReceipts_CommandType_NormalizedKey",
                    StringComparison.OrdinalIgnoreCase) ||
                current.Message.Contains(
                    "UNIQUE constraint failed: ProductCommandReceipts.CommandType, ProductCommandReceipts.NormalizedKey",
                    StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool IsNormalizedSkuUniqueConstraint(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current.Message.Contains("IX_Variants_Sku", StringComparison.OrdinalIgnoreCase) ||
                current.Message.Contains(
                    "UNIQUE constraint failed: Variants.Sku",
                    StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
