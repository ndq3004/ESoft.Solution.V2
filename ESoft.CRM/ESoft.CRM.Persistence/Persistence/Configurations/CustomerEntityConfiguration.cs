using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.CRM.Infrastructure.Persistence.Configurations
{
    public class CustomerEntityConfiguration : IEntityTypeConfiguration<Domain.Entities.Customer>
    {
        public void Configure(EntityTypeBuilder<Domain.Entities.Customer> builder)
        {
            // Configure the Customer entity properties and relationships here
            builder.ToTable("Customers");
            builder.HasKey(c => c.Id);
            builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
            builder.Property(c => c.Email).IsRequired().HasMaxLength(100);
            builder.Property(c => c.Version).IsConcurrencyToken();
            builder.Property(c => c.UpdatedAtUtc).IsRequired();
            builder.Property(c => c.Locale).HasMaxLength(16).IsRequired();

            // Add any additional configurations as needed
        }
    }
}
