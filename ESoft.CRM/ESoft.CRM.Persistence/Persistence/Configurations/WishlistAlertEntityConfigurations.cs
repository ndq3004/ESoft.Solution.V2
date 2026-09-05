using ESoft.CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace ESoft.CRM.Infrastructure.Persistence.Configurations;
public sealed class WishlistEventReceiptConfiguration:IEntityTypeConfiguration<WishlistEventReceipt>
{public void Configure(EntityTypeBuilder<WishlistEventReceipt>b){b.ToTable("WishlistEventReceipts");b.HasKey(x=>x.Id);b.Property(x=>x.Id).ValueGeneratedNever();b.Property(x=>x.EventType).HasMaxLength(100).IsRequired();}}
public sealed class WishlistNotificationOutboxConfiguration:IEntityTypeConfiguration<WishlistNotificationOutbox>
{public void Configure(EntityTypeBuilder<WishlistNotificationOutbox>b){b.ToTable("WishlistNotificationOutbox");b.HasKey(x=>x.Id);b.Property(x=>x.ConditionKey).HasMaxLength(250).IsRequired();b.Property(x=>x.Recipient).HasMaxLength(254).IsRequired();b.Property(x=>x.Subject).HasMaxLength(200).IsRequired();b.Property(x=>x.Body).HasMaxLength(2000).IsRequired();b.Property(x=>x.Status).HasMaxLength(20).IsRequired();b.Property(x=>x.FailureReason).HasMaxLength(500);b.HasIndex(x=>x.ConditionKey).IsUnique();b.HasIndex(x=>new{x.Status,x.NextAttemptAtUtc});b.HasOne<Customer>().WithMany().HasForeignKey(x=>x.CustomerId).OnDelete(DeleteBehavior.Cascade);}}
