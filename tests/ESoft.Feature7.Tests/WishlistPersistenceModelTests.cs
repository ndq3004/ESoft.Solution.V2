using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ESoft.Feature7.Tests;

public sealed class WishlistPersistenceModelTests
{
    [Fact]
    public void Wishlist_model_enforces_ownership_uniqueness_and_concurrency()
    {
        using var db = Context();
        var entity = db.Model.FindEntityType(typeof(Wishlist))!;

        Assert.True(entity.FindProperty(nameof(Wishlist.Version))!.IsConcurrencyToken);
        Assert.Contains(entity.GetIndexes(), index => index.IsUnique &&
            Names(index).SequenceEqual([nameof(Wishlist.CustomerId), nameof(Wishlist.NormalizedName)]));
        Assert.Contains(entity.GetIndexes(), index => index.IsUnique &&
            Names(index).SequenceEqual([nameof(Wishlist.CustomerId), nameof(Wishlist.IsDefault)]));
        Assert.Equal(DeleteBehavior.Cascade, entity.GetForeignKeys().Single().DeleteBehavior);
    }

    [Fact]
    public void Wishlist_item_model_prevents_duplicate_variant_per_list()
    {
        using var db = Context();
        var entity = db.Model.FindEntityType(typeof(WishlistItem))!;

        Assert.True(entity.FindProperty(nameof(WishlistItem.Version))!.IsConcurrencyToken);
        Assert.Contains(entity.GetIndexes(), index => index.IsUnique &&
            Names(index).SequenceEqual([nameof(WishlistItem.WishlistId), nameof(WishlistItem.VariantId)]));
        Assert.Equal(DeleteBehavior.Cascade, entity.GetForeignKeys().Single().DeleteBehavior);
    }

    private static string[] Names(IReadOnlyIndex index) => index.Properties.Select(x => x.Name).ToArray();

    private static WriteDbContext Context()
    {
        var options = new DbContextOptionsBuilder<WriteDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=Feature7ModelOnly;Trusted_Connection=True")
            .Options;
        return new WriteDbContext(options);
    }
}
