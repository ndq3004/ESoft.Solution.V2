using Microsoft.AspNetCore.Authorization;

namespace Esoft.Core.Security;

public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

public sealed record CustomerResource(Guid CustomerId);

public sealed class CustomerOwnerRequirement : IAuthorizationRequirement;

internal sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> RolePermissions =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [EsoftRoles.Customer] = Set(
                EsoftPermissions.OrdersCreate, EsoftPermissions.OrdersReadOwn,
                EsoftPermissions.CartManageOwn, EsoftPermissions.CustomersManageOwn,
                EsoftPermissions.NotificationsReadOwn),
            [EsoftRoles.Administrator] = EsoftPermissions.All,
            [EsoftRoles.Support] = Set(
                EsoftPermissions.OrdersReadAny, EsoftPermissions.CustomersReadAny,
                EsoftPermissions.NotificationsReadOwn),
            [EsoftRoles.Fulfillment] = Set(
                EsoftPermissions.OrdersReadAny, EsoftPermissions.OrdersManageFulfillment),
            [EsoftRoles.Reporting] = Set(
                EsoftPermissions.OrdersReadAny, EsoftPermissions.ReportsRead)
        };

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var direct = context.User.FindAll(EsoftClaims.Permission)
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var rolePermissions = context.User.FindAll(EsoftClaims.Role)
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(RolePermissions.ContainsKey)
            .SelectMany(role => RolePermissions[role]);

        if (direct.Concat(rolePermissions).Contains(requirement.Permission, StringComparer.OrdinalIgnoreCase))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }

    private static IReadOnlySet<string> Set(params string[] permissions) =>
        new HashSet<string>(permissions, StringComparer.OrdinalIgnoreCase);
}

internal sealed class CustomerOwnerAuthorizationHandler
    : AuthorizationHandler<CustomerOwnerRequirement, CustomerResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CustomerOwnerRequirement requirement,
        CustomerResource resource)
    {
        var customerClaim = context.User.FindFirst(EsoftClaims.CustomerId)?.Value;
        var isOwner = Guid.TryParse(customerClaim, out var customerId) && customerId == resource.CustomerId;
        var canReadAny = context.User.HasClaim(
            EsoftClaims.Permission, EsoftPermissions.OrdersReadAny);

        if (isOwner || canReadAny || context.User.IsInRole(EsoftRoles.Administrator)
            || context.User.IsInRole(EsoftRoles.Support)
            || context.User.IsInRole(EsoftRoles.Fulfillment)
            || context.User.IsInRole(EsoftRoles.Reporting))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
