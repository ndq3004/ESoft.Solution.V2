using ESoft.Products.Application.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class ProductCommandReceipt
{
    private ProductCommandReceipt() { }

    public ProductCommandReceipt(
        string commandType,
        string normalizedKey,
        string requestFingerprint,
        Guid productId,
        long aggregateVersion,
        DateTimeOffset createdAtUtc)
    {
        Id = Guid.NewGuid();
        CommandType = commandType;
        NormalizedKey = normalizedKey;
        RequestFingerprint = requestFingerprint;
        ProductId = productId;
        AggregateVersion = aggregateVersion;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public string CommandType { get; private set; } = null!;
    public string NormalizedKey { get; private set; } = null!;
    public string RequestFingerprint { get; private set; } = null!;
    public Guid ProductId { get; private set; }
    public long AggregateVersion { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
}

public sealed class ProductCommandReceiptConfiguration : IEntityTypeConfiguration<ProductCommandReceipt>
{
    public void Configure(EntityTypeBuilder<ProductCommandReceipt> builder)
    {
        builder.ToTable("ProductCommandReceipts");
        builder.HasKey(receipt => receipt.Id);
        builder.Property(receipt => receipt.Id).ValueGeneratedNever();
        builder.Property(receipt => receipt.CommandType).HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.Property(receipt => receipt.NormalizedKey).HasMaxLength(128).IsUnicode(false).IsRequired();
        builder.Property(receipt => receipt.RequestFingerprint).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.HasIndex(receipt => new { receipt.CommandType, receipt.NormalizedKey }).IsUnique();
        builder.HasOne<ESoft.Products.Domain.Product>()
            .WithMany()
            .HasForeignKey(receipt => receipt.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class EfProductCommandReceiptStore(ProductsDbContext dbContext)
    : IProductCommandReceiptStore
{
    public Task<ProductCommandReceiptSnapshot?> FindAsync(
        string commandType,
        string normalizedKey,
        CancellationToken cancellationToken) => dbContext.ProductCommandReceipts
        .AsNoTracking()
        .Where(receipt => receipt.CommandType == commandType && receipt.NormalizedKey == normalizedKey)
        .Select(receipt => new ProductCommandReceiptSnapshot(
            receipt.RequestFingerprint,
            receipt.ProductId,
            receipt.AggregateVersion))
        .SingleOrDefaultAsync(cancellationToken);

    public Task AddAsync(
        string commandType,
        string normalizedKey,
        string requestFingerprint,
        Guid productId,
        long aggregateVersion,
        DateTimeOffset createdAtUtc,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        dbContext.ProductCommandReceipts.Add(new ProductCommandReceipt(
            commandType,
            normalizedKey,
            requestFingerprint,
            productId,
            aggregateVersion,
            createdAtUtc));
        return Task.CompletedTask;
    }

    public Task<ProductCommandReceiptSnapshot?> ResolveAfterUniqueConflictAsync(
        string commandType,
        string normalizedKey,
        CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();
        return FindAsync(commandType, normalizedKey, cancellationToken);
    }
}
