using ESoft.Authorization.Abstractions;
using Esoft.Core.Security;

namespace ESoft.P3.Tests;

public sealed class AuthorizationAbstractionTests
{
    [Fact]
    public void PrincipalContextNormalizesRolesAndPermissions()
    {
        var principal = new PrincipalContext(
            Guid.NewGuid(),
            Guid.NewGuid(),
            tenantId: null,
            roles: [" Customer ", "customer", ""],
            permissions: [" orders.read ", "ORDERS.READ"]);

        Assert.Single(principal.Roles);
        Assert.Contains("Customer", principal.Roles);
        Assert.Single(principal.Permissions);
        Assert.Contains("orders.read", principal.Permissions);
    }

    [Fact]
    public void AuthorizationRequestContainsNoHttpOrTokenDependency()
    {
        var customerId = Guid.NewGuid();
        var request = new AuthorizationRequest(
            new PrincipalContext(Guid.NewGuid(), customerId, tenantId: null),
            AuthorizationActions.Orders.Read,
            new ResourceReference(
                AuthorizationResourceTypes.Order,
                Guid.NewGuid().ToString(),
                ownerCustomerId: customerId,
                attributes: new Dictionary<string, object?> { ["status"] = "Paid" }));

        Assert.Equal(AuthorizationActions.Orders.Read, request.Action);
        Assert.Equal(customerId, request.Resource!.OwnerCustomerId);
        Assert.Equal("Paid", request.Resource.Attributes["status"]);
    }

    [Fact]
    public void ActionCatalogUsesUniqueResourceOperationNames()
    {
        Assert.Equal(AuthorizationActions.All.Count, AuthorizationActions.All.Distinct().Count());
        Assert.All(AuthorizationActions.All, action =>
        {
            var segments = action.Split('.');
            Assert.Equal(2, segments.Length);
            Assert.All(segments, segment => Assert.Matches("^[a-z][a-z0-9-]*$", segment));
        });
    }

    [Fact]
    public void CurrentPolicyConstantsRemainCompatibleWithNewCatalog()
    {
        Assert.Equal(AuthorizationActions.Orders.Create, EsoftPermissions.OrdersCreate);
        Assert.Equal(AuthorizationActions.Orders.Read, EsoftPolicies.OrdersRead);
        Assert.Equal(AuthorizationActions.Catalog.Manage, EsoftPermissions.CatalogManage);
        Assert.Equal(AuthorizationActions.Promotions.Manage, EsoftPermissions.PromotionsManage);
        Assert.Equal(AuthorizationActions.Notifications.Read, EsoftPolicies.NotificationsRead);
        Assert.Equal(AuthorizationActions.Reports.Read, EsoftPermissions.ReportsRead);
    }

    [Theory]
    [InlineData("", "id")]
    [InlineData("order", "")]
    public void ResourceReferenceRejectsMissingIdentity(string type, string id)
    {
        Assert.Throws<ArgumentException>(() => new ResourceReference(type, id));
    }

    [Fact]
    public void DecisionRequiresTraceableReasonAndPolicyVersion()
    {
        Assert.Throws<ArgumentException>(() => new AuthorizationDecision(true, "", "v1"));
        Assert.Throws<ArgumentException>(() => new AuthorizationDecision(false, "DENIED", ""));
    }
}
