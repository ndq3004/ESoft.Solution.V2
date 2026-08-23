using ESoft.CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.CRM.Infrastructure.Persistence.Configurations;

public sealed class CustomerAddressEntityConfiguration : IEntityTypeConfiguration<CustomerAddress>
{
    public void Configure(EntityTypeBuilder<CustomerAddress> builder)
    {
        builder.ToTable("CustomerAddresses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Label).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Recipient).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Line1).HasMaxLength(250).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PostalCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => new { x.CustomerId, x.IsDefaultShipping }).HasFilter("[IsDefaultShipping] = 1");
        builder.HasIndex(x => new { x.CustomerId, x.IsDefaultBilling }).HasFilter("[IsDefaultBilling] = 1");
        builder.HasOne<Customer>().WithMany(x => x.Addresses).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
    }
}
