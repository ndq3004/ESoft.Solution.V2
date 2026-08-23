using ESoft.CRM.Domain.Entities;
using Xunit;
using ESoft.Core.Logging;

namespace ESoft.Feature5.Tests;

public sealed class CustomerAccountHappyPathTests
{
    [Fact]
    public void Customer_can_create_profile_and_normalize_email()
    {
        var id = Guid.NewGuid();
        var customer = new Customer(id, "  Nguyen An  ", " AN@EXAMPLE.COM ");

        Assert.Equal(id, customer.Id);
        Assert.Equal("Nguyen An", customer.Name);
        Assert.Equal("an@example.com", customer.Email);
        Assert.True(customer.Version > 0);
    }

    [Fact]
    public void Customer_can_keep_multiple_addresses_with_shipping_and_billing_defaults()
    {
        var customer = new Customer(Guid.NewGuid(), "An", "an@example.com");
        var home = customer.AddAddress("Home", "Nguyen An", "1 Main Street", "Bangkok", "10110", "th", true, true);
        var office = customer.AddAddress("Office", "Nguyen An", "2 Work Road", "Bangkok", "10120", "TH", true, false);

        Assert.Equal(2, customer.Addresses.Count);
        Assert.True(home.IsDefaultShipping);
        Assert.True(home.IsDefaultBilling);
        Assert.False(office.IsDefaultShipping);
    }

    [Fact]
    public void Customer_can_change_each_default_independently()
    {
        var customer = new Customer(Guid.NewGuid(), "An", "an@example.com");
        var first = customer.AddAddress("Home", "An", "1 Main Street", "Bangkok", "10110", "TH", true, true);
        var second = customer.AddAddress("Office", "An", "2 Work Road", "Bangkok", "10120", "TH", true, true);

        customer.SetDefaultShipping(second.Id);
        customer.SetDefaultBilling(first.Id);

        Assert.False(first.IsDefaultShipping);
        Assert.True(second.IsDefaultShipping);
        Assert.True(first.IsDefaultBilling);
        Assert.False(second.IsDefaultBilling);
    }

    [Fact]
    public void Checkout_address_snapshot_is_immutable_after_default_changes()
    {
        var customer = new Customer(Guid.NewGuid(), "An", "an@example.com");
        var address = customer.AddAddress("Home", "An", "1 Main Street", "Bangkok", "10110", "TH", true, true);
        var snapshot = customer.Snapshot(address.Id);

        customer.AddAddress("Office", "An", "2 Work Road", "Bangkok", "10120", "TH", true, true);
        customer.SetDefaultShipping(customer.Addresses.Last().Id);

        Assert.Equal(address.Id, snapshot.AddressId);
        Assert.Equal("1 Main Street", snapshot.Line1);
        Assert.Equal("10110", snapshot.PostalCode);
    }

    [Fact]
    public void Pii_redactor_removes_email_and_authorization_tokens()
    {
        var value = PiiRedactor.Redact("email=an@example.com Authorization: Bearer eyJhbGciOiJIUzI1NiJ9.token");
        Assert.DoesNotContain("an@example.com", value);
        Assert.DoesNotContain("eyJhbGci", value);
    }
}
