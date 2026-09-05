using ESoft.CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ESoft.CRM.Infrastructure.Persistence
{
    public class WriteDbContext : DbContext
    {
        public WriteDbContext(DbContextOptions<WriteDbContext> options) : base(options)
        {

        }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<CustomerAddress> CustomerAddresses { get; set; }
        public DbSet<Wishlist> Wishlists { get; set; }
        public DbSet<WishlistItem> WishlistItems { get; set; }
        public DbSet<WishlistMoveReceipt> WishlistMoveReceipts { get; set; }
        public DbSet<WishlistEventReceipt> WishlistEventReceipts { get; set; }
        public DbSet<WishlistNotificationOutbox> WishlistNotificationOutbox { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // You can use modelBuilder.ApplyConfigurationsFromAssembly
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(WriteDbContext).Assembly);

            // Other entity configuration
        }
    }
}
