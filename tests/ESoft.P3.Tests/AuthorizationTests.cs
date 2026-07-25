using System.Security.Claims;
using ESoft.Authorization.Abstractions;
using Esoft.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ESoft.P3.Tests;

public sealed class AuthorizationTests
{
    [Theory]
    [InlineData(EsoftRoles.Customer, EsoftPolicies.OrdersCreate, true)]
    [InlineData(EsoftRoles.Customer, EsoftPolicies.CatalogManage, false)]
    [InlineData(EsoftRoles.Administrator, EsoftPolicies.CatalogManage, true)]
    [InlineData(EsoftRoles.Support, EsoftPolicies.CatalogManage, false)]
    [InlineData(EsoftRoles.Fulfillment, EsoftPolicies.OrdersCreate, false)]
    [InlineData(EsoftRoles.Reporting, EsoftPolicies.OrdersCreate, false)]
    public async Task RolePermissionMatrixIsEnforced(string role, string policy, bool expected)
    {
        await using var provider = BuildProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var result = await authorization.AuthorizeAsync(Principal(role), resource: null, policy);
        Assert.Equal(expected, result.Succeeded);
    }

    [Fact]
    public async Task DirectPermissionClaimIsSupported()
    {
        await using var provider = BuildProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var principal = Principal(null, new Claim(EsoftClaims.Permission, EsoftPermissions.PromotionsManage));
        Assert.True((await authorization.AuthorizeAsync(
            principal, null, EsoftPolicies.PromotionsManage)).Succeeded);
    }

    [Fact]
    public async Task CustomerCannotReadAnotherCustomersOrder()
    {
        await using var provider = BuildProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var customerA = Guid.NewGuid();
        var principal = Principal(
            EsoftRoles.Customer,
            new Claim(EsoftClaims.CustomerId, customerA.ToString()));

        Assert.True((await authorization.AuthorizeAsync(
            principal,
            AuthorizationResources.Order(Guid.NewGuid(), customerA),
            EsoftPolicies.OrdersRead)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(
            principal,
            AuthorizationResources.Order(Guid.NewGuid(), Guid.NewGuid()),
            EsoftPolicies.OrdersRead)).Succeeded);
    }

    [Fact]
    public async Task CartPoliciesUseResourceOwnership()
    {
        await using var provider = BuildProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var customerId = Guid.NewGuid();
        var principal = Principal(
            EsoftRoles.Customer,
            new Claim(EsoftClaims.CustomerId, customerId.ToString()));

        Assert.True((await authorization.AuthorizeAsync(
            principal,
            AuthorizationResources.Cart(customerId),
            EsoftPolicies.CartModify)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(
            principal,
            AuthorizationResources.Cart(Guid.NewGuid()),
            EsoftPolicies.CartModify)).Succeeded);
    }

    [Fact]
    public async Task CustomerProfileCreationUsesTrustedCustomerResource()
    {
        await using var provider = BuildProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var customerId = Guid.NewGuid();
        var principal = Principal(
            EsoftRoles.Customer,
            new Claim(EsoftClaims.CustomerId, customerId.ToString()));

        Assert.True((await authorization.AuthorizeAsync(
            principal,
            AuthorizationResources.Customer(customerId),
            EsoftPolicies.CustomersCreate)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(
            principal,
            AuthorizationResources.Customer(Guid.NewGuid()),
            EsoftPolicies.CustomersCreate)).Succeeded);
    }

    [Fact]
    public async Task NotificationReadFailsClosedWithoutTrustedOwner()
    {
        await using var provider = BuildProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();

        Assert.False((await authorization.AuthorizeAsync(
            Principal(EsoftRoles.Customer),
            resource: null,
            EsoftPolicies.NotificationsRead)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(
            Principal(EsoftRoles.Administrator),
            resource: null,
            EsoftPolicies.NotificationsRead)).Succeeded);
    }

    [Fact]
    public async Task AuthenticatedCustomerCanUseRealtimePolicy()
    {
        await using var provider = BuildProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();

        Assert.True((await authorization.AuthorizeAsync(
            Principal(EsoftRoles.Customer),
            resource: null,
            EsoftPolicies.RealtimeConnect)).Succeeded);
    }

    [Fact]
    public async Task AnonymousPrincipalFailsFallbackPolicy()
    {
        await using var provider = BuildProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();
        var fallbackPolicy = await policyProvider.GetFallbackPolicyAsync();
        Assert.NotNull(fallbackPolicy);
        var result = await authorization.AuthorizeAsync(
            new ClaimsPrincipal(new ClaimsIdentity()),
            resource: null,
            fallbackPolicy);
        Assert.False(result.Succeeded);
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEsoftSecurity(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Authentication:Authority"] = "https://issuer.example.test",
                ["Authentication:Audience"] = "esoft-tests"
            }).Build());
        return services.BuildServiceProvider();
    }

    private static ClaimsPrincipal Principal(string? role, params Claim[] additionalClaims)
    {
        var claims = new List<Claim>
        {
            new("sub", Guid.NewGuid().ToString()),
            new("iss", "https://issuer.example.test")
        };
        if (role is not null) claims.Add(new Claim(EsoftClaims.Role, role));
        claims.AddRange(additionalClaims);
        return new ClaimsPrincipal(new ClaimsIdentity(
            claims, "P3Tests", nameType: "name", roleType: EsoftClaims.Role));
    }
}
