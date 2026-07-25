using ESoft.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ESoft.Identity.Infrastructure;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var identity = modelBuilder.Entity<ExternalIdentity>();
        identity.ToTable("ExternalIdentities");
        identity.HasKey(x => x.Id);
        identity.HasIndex(x => new { x.Issuer, x.Subject }).IsUnique();
        identity.HasIndex(x => x.InternalPrincipalId).IsUnique();
        identity.HasIndex(x => x.CustomerId).IsUnique().HasFilter("[CustomerId] IS NOT NULL");
        identity.Property(x => x.Provider).HasMaxLength(64).IsRequired();
        identity.Property(x => x.Issuer).HasMaxLength(512).IsRequired();
        identity.Property(x => x.Subject).HasMaxLength(256).IsRequired();
        identity.Property(x => x.Email).HasMaxLength(320);
        identity.Property(x => x.DisplayName).HasMaxLength(256);
        identity.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
    }
}

public sealed class EfExternalIdentityRepository(IdentityDbContext dbContext)
    : IExternalIdentityRepository
{
    public Task<ExternalIdentity?> GetAsync(
        string issuer,
        string subject,
        CancellationToken cancellationToken = default) =>
        dbContext.ExternalIdentities.SingleOrDefaultAsync(
            identity => identity.Issuer == issuer.TrimEnd('/') && identity.Subject == subject.Trim(),
            cancellationToken);

    public Task AddAsync(ExternalIdentity identity, CancellationToken cancellationToken = default) =>
        dbContext.ExternalIdentities.AddAsync(identity, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}

public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Identity")
            ?? throw new InvalidOperationException("Set ConnectionStrings__Identity before using EF tools.");
        return new IdentityDbContext(
            new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer(connection).Options);
    }
}
