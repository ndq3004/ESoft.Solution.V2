using ESoft.Authorization.Abstractions;
using ESoft.Authorization.Local;
using Esoft.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ESoft.P3.Tests;

public sealed class LocalAuthorizationDecisionTests
{
    [Fact]
    public async Task CustomerCanReadOwnedOrder()
    {
        var customerId = Guid.NewGuid();
        var service = new LocalAuthorizationDecisionService();
        var decision = await service.AuthorizeAsync(new AuthorizationRequest(
            Principal(AuthorizationRoles.Customer, customerId),
            AuthorizationActions.Orders.Read,
            AuthorizationResources.Order(Guid.NewGuid(), customerId, "Paid")));

        Assert.True(decision.Allowed);
        Assert.Equal("ALLOWED_RESOURCE_OWNER", decision.ReasonCode);
        Assert.Equal(LocalAuthorizationOptions.DefaultPolicyVersion, decision.PolicyVersion);
    }

    [Fact]
    public async Task CustomerCannotReadAnotherCustomersOrder()
    {
        var service = new LocalAuthorizationDecisionService();
        var decision = await service.AuthorizeAsync(new AuthorizationRequest(
            Principal(AuthorizationRoles.Customer, Guid.NewGuid()),
            AuthorizationActions.Orders.Read,
            AuthorizationResources.Order(Guid.NewGuid(), Guid.NewGuid())));

        Assert.False(decision.Allowed);
        Assert.Equal("DENIED_RESOURCE_OWNERSHIP", decision.ReasonCode);
    }

    [Fact]
    public async Task SupportCanReadCrossCustomerOrder()
    {
        var service = new LocalAuthorizationDecisionService();
        var decision = await service.AuthorizeAsync(new AuthorizationRequest(
            Principal(AuthorizationRoles.Support),
            AuthorizationActions.Orders.Read,
            AuthorizationResources.Order(Guid.NewGuid(), Guid.NewGuid())));

        Assert.True(decision.Allowed);
        Assert.Equal("ALLOWED_CAPABILITY", decision.ReasonCode);
    }

    [Fact]
    public async Task UnknownActionFailsClosed()
    {
        var service = new LocalAuthorizationDecisionService();
        var decision = await service.AuthorizeAsync(new AuthorizationRequest(
            Principal(AuthorizationRoles.Administrator),
            "orders.unknown"));

        Assert.False(decision.Allowed);
        Assert.Equal("DENIED_UNKNOWN_ACTION", decision.ReasonCode);
    }

    [Fact]
    public async Task MissingPrincipalFailsClosed()
    {
        var service = new LocalAuthorizationDecisionService();
        var decision = await service.AuthorizeAsync(new AuthorizationRequest(
            new PrincipalContext(null, null, null, roles: [AuthorizationRoles.Administrator]),
            AuthorizationActions.Catalog.Manage));

        Assert.False(decision.Allowed);
        Assert.Equal("DENIED_MISSING_PRINCIPAL", decision.ReasonCode);
    }

    [Fact]
    public async Task OwnerScopedOrderActionRequiresResource()
    {
        var service = new LocalAuthorizationDecisionService();
        var decision = await service.AuthorizeAsync(new AuthorizationRequest(
            Principal(AuthorizationRoles.Customer, Guid.NewGuid()),
            AuthorizationActions.Orders.Read));

        Assert.False(decision.Allowed);
        Assert.Equal("DENIED_MISSING_RESOURCE", decision.ReasonCode);
    }

    [Fact]
    public async Task AspNetAdapterUsesConfiguredPolicyVersion()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEsoftSecurity(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Authentication:Authority"] = "https://issuer.example.test",
                ["Authentication:Audience"] = "esoft-tests",
                ["Authorization:PolicyVersion"] = "policy-2026-07-25"
            }).Build());

        await using var provider = services.BuildServiceProvider();
        var decisionService = provider.GetRequiredService<IAuthorizationDecisionService>();
        var decision = await decisionService.AuthorizeAsync(new AuthorizationRequest(
            Principal(AuthorizationRoles.Administrator),
            AuthorizationActions.Catalog.Manage));

        Assert.True(decision.Allowed);
        Assert.Equal("policy-2026-07-25", decision.PolicyVersion);
    }

    [Fact]
    public async Task AspNetAdapterFailsClosedWhenEvaluatorThrows()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEsoftSecurity(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Authentication:Authority"] = "https://issuer.example.test",
                ["Authentication:Audience"] = "esoft-tests"
            }).Build());
        services.AddSingleton<IAuthorizationDecisionService, ThrowingDecisionService>();

        await using var provider = services.BuildServiceProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var claims = new[]
        {
            new System.Security.Claims.Claim("sub", Guid.NewGuid().ToString()),
            new System.Security.Claims.Claim(EsoftClaims.Role, EsoftRoles.Administrator)
        };
        var principal = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity(
                claims, "P3Tests", roleType: EsoftClaims.Role, nameType: "name"));

        var result = await authorization.AuthorizeAsync(
            principal, resource: null, EsoftPolicies.CatalogManage);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task EveryCatalogActionIsRecognizedForAdministrator()
    {
        var service = new LocalAuthorizationDecisionService();
        var principal = Principal(AuthorizationRoles.Administrator);

        foreach (var action in AuthorizationActions.All)
        {
            var decision = await service.AuthorizeAsync(
                new AuthorizationRequest(principal, action));
            Assert.True(decision.Allowed, $"Administrator action was not registered: {action}");
        }
    }

    [Fact]
    public void CacheKeyIsDeterministicAndPolicyVersionSensitive()
    {
        var factory = new AuthorizationCacheKeyFactory();
        var principalId = Guid.NewGuid();
        var requestA = new AuthorizationRequest(
            new PrincipalContext(
                principalId, null, null,
                roles: [AuthorizationRoles.Support, AuthorizationRoles.Reporting],
                permissions: [AuthorizationCapabilities.OrdersReadAny]),
            AuthorizationActions.Orders.Read);
        var requestB = new AuthorizationRequest(
            new PrincipalContext(
                principalId, null, null,
                roles: [AuthorizationRoles.Reporting, AuthorizationRoles.Support],
                permissions: [AuthorizationCapabilities.OrdersReadAny]),
            AuthorizationActions.Orders.Read);

        Assert.Equal(
            factory.Create(requestA, "v1"),
            factory.Create(requestB, "v1"));
        Assert.NotEqual(
            factory.Create(requestA, "v1"),
            factory.Create(requestA, "v2"));
    }

    [Fact]
    public async Task CacheRequiresVersionForResourceDecisions()
    {
        var inner = new LocalAuthorizationDecisionService();
        var options = new LocalAuthorizationOptions
        {
            CacheDuration = TimeSpan.FromSeconds(5)
        };
        var service = new CachingAuthorizationDecisionService(
            inner,
            new AuthorizationCacheKeyFactory(),
            options);
        var principal = Principal(AuthorizationRoles.Administrator);
        var administrativeRequest = new AuthorizationRequest(
            principal, AuthorizationActions.Catalog.Manage);
        var first = await service.AuthorizeAsync(administrativeRequest);
        var second = await service.AuthorizeAsync(administrativeRequest);
        Assert.Same(first, second);

        var resourceRequest = new AuthorizationRequest(
            principal,
            AuthorizationActions.Orders.Read,
            AuthorizationResources.Order(Guid.NewGuid(), Guid.NewGuid()));
        var resourceFirst = await service.AuthorizeAsync(resourceRequest);
        var resourceSecond = await service.AuthorizeAsync(resourceRequest);
        Assert.NotSame(resourceFirst, resourceSecond);
    }

    [Theory]
    [InlineData("Remote")]
    [InlineData("unsupported")]
    public void UnsupportedOrUninstalledAuthorizationModeFailsStartup(string mode)
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Authentication:Authority"] = "https://issuer.example.test",
                ["Authentication:Audience"] = "esoft-tests",
                ["Authorization:Mode"] = mode
            }).Build();

        Assert.Throws<InvalidOperationException>(() => services.AddEsoftSecurity(configuration));
    }

    private static PrincipalContext Principal(string role, Guid? customerId = null) =>
        new(Guid.NewGuid(), customerId, null, roles: [role]);

    private sealed class ThrowingDecisionService : IAuthorizationDecisionService
    {
        public Task<AuthorizationDecision> AuthorizeAsync(
            AuthorizationRequest request,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated evaluator failure.");
    }
}
