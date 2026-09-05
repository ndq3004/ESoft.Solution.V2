using ESoft.CRM.Domain.Entities;
using Xunit;

namespace ESoft.Feature7.Tests;

public sealed class WishlistDomainTests
{
    [Fact]
    public void Wishlist_normalizes_name_and_tracks_concurrency_version()
    {
        var wishlist = Wishlist.Create(Guid.NewGuid(), "  Holiday Gifts  ", true);
        var initialVersion = wishlist.Version;

        wishlist.Rename("Family");

        Assert.Equal("Family", wishlist.Name);
        Assert.Equal("FAMILY", wishlist.NormalizedName);
        Assert.True(wishlist.IsDefault);
        Assert.True(wishlist.Version > initialVersion);
    }

    [Fact]
    public void Add_or_update_variant_is_idempotent_and_updates_alert_choices()
    {
        var wishlist = Wishlist.Create(Guid.NewGuid(), "Saved");
        var productId = Guid.NewGuid();
        var variantId = Guid.NewGuid();

        var created = wishlist.AddOrUpdateItem(productId, variantId, 1, false, false);
        var updated = wishlist.AddOrUpdateItem(productId, variantId, 3, true, true);

        Assert.Same(created, updated);
        Assert.Single(wishlist.Items);
        Assert.Equal(3, updated.DesiredQuantity);
        Assert.True(updated.PriceDropAlertEnabled);
        Assert.True(updated.BackInStockAlertEnabled);
        Assert.True(updated.Version > 1);
    }

    [Fact]
    public void Existing_variant_cannot_be_rebound_to_another_product()
    {
        var wishlist = Wishlist.Create(Guid.NewGuid(), "Saved");
        var variantId = Guid.NewGuid();
        wishlist.AddOrUpdateItem(Guid.NewGuid(), variantId, 1, false, false);

        Assert.Throws<InvalidOperationException>(() =>
            wishlist.AddOrUpdateItem(Guid.NewGuid(), variantId, 1, false, false));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Desired_quantity_outside_limits_is_rejected(int quantity)
    {
        var wishlist = Wishlist.Create(Guid.NewGuid(), "Saved");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            wishlist.AddOrUpdateItem(Guid.NewGuid(), Guid.NewGuid(), quantity, false, false));
    }

    [Fact]
    public void Removing_unknown_item_is_safe_and_does_not_change_version()
    {
        var wishlist = Wishlist.Create(Guid.NewGuid(), "Saved");
        var version = wishlist.Version;

        Assert.False(wishlist.RemoveItem(Guid.NewGuid()));
        Assert.Equal(version, wishlist.Version);
    }
}
