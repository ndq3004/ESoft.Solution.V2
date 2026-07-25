using ESoft.Authorization.Abstractions;

namespace ESoft.Authorization.Local;

public sealed class LocalAuthorizationDecisionService : IAuthorizationDecisionService
{
    private const string AllowedAdministrator = "ALLOWED_ADMINISTRATOR";
    private const string AllowedCapability = "ALLOWED_CAPABILITY";
    private const string AllowedOwner = "ALLOWED_RESOURCE_OWNER";
    private const string DeniedUnknownAction = "DENIED_UNKNOWN_ACTION";
    private const string DeniedMissingPrincipal = "DENIED_MISSING_PRINCIPAL";
    private const string DeniedMissingResource = "DENIED_MISSING_RESOURCE";
    private const string DeniedResourceOwnership = "DENIED_RESOURCE_OWNERSHIP";
    private const string DeniedCapability = "DENIED_CAPABILITY";

    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> RoleCapabilities =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [AuthorizationRoles.Customer] = Set(
                AuthorizationCapabilities.OrdersCreate,
                AuthorizationCapabilities.OrdersReadOwn,
                AuthorizationCapabilities.CartManageOwn,
                AuthorizationCapabilities.CustomersManageOwn,
                AuthorizationCapabilities.NotificationsReadOwn,
                AuthorizationCapabilities.RealtimeConnect),
            [AuthorizationRoles.Administrator] = AuthorizationCapabilities.All,
            [AuthorizationRoles.Support] = Set(
                AuthorizationCapabilities.OrdersReadAny,
                AuthorizationCapabilities.CustomersReadAny,
                AuthorizationCapabilities.NotificationsReadOwn,
                AuthorizationCapabilities.RealtimeConnect),
            [AuthorizationRoles.Fulfillment] = Set(
                AuthorizationCapabilities.OrdersReadAny,
                AuthorizationCapabilities.OrdersManageFulfillment,
                AuthorizationCapabilities.RealtimeConnect),
            [AuthorizationRoles.Reporting] = Set(
                AuthorizationCapabilities.OrdersReadAny,
                AuthorizationCapabilities.ReportsRead,
                AuthorizationCapabilities.RealtimeConnect)
        };

    private static readonly IReadOnlyDictionary<string, ActionRule> Rules =
        new Dictionary<string, ActionRule>(StringComparer.OrdinalIgnoreCase)
        {
            [AuthorizationActions.Orders.Create] = Required(AuthorizationCapabilities.OrdersCreate),
            [AuthorizationActions.Orders.Read] = Scoped(
                AuthorizationCapabilities.OrdersReadOwn,
                AuthorizationCapabilities.OrdersReadAny),
            [AuthorizationActions.Orders.Cancel] = Required(AuthorizationCapabilities.OrdersCreate),
            [AuthorizationActions.Orders.Refund] = AdministratorOnly(),
            [AuthorizationActions.Orders.Fulfill] = Required(AuthorizationCapabilities.OrdersManageFulfillment),
            [AuthorizationActions.Carts.Read] = Scoped(
                AuthorizationCapabilities.CartManageOwn),
            [AuthorizationActions.Carts.Modify] = Scoped(
                AuthorizationCapabilities.CartManageOwn),
            [AuthorizationActions.Customers.Read] = Scoped(
                AuthorizationCapabilities.CustomersManageOwn,
                AuthorizationCapabilities.CustomersReadAny,
                allowOwnWithoutResource: true),
            [AuthorizationActions.Customers.Create] = Scoped(
                AuthorizationCapabilities.CustomersManageOwn),
            [AuthorizationActions.Customers.Update] = Scoped(
                AuthorizationCapabilities.CustomersManageOwn,
                AuthorizationCapabilities.CustomersReadAny,
                allowOwnWithoutResource: true),
            [AuthorizationActions.Catalog.Read] = Required(AuthorizationCapabilities.CatalogManage),
            [AuthorizationActions.Catalog.Index] = Required(AuthorizationCapabilities.CatalogManage),
            [AuthorizationActions.Catalog.Manage] = Required(AuthorizationCapabilities.CatalogManage),
            [AuthorizationActions.Promotions.Evaluate] = Required(AuthorizationCapabilities.PromotionsManage),
            [AuthorizationActions.Promotions.Manage] = Required(AuthorizationCapabilities.PromotionsManage),
            [AuthorizationActions.Inventory.Reserve] = AdministratorOnly(),
            [AuthorizationActions.Inventory.Release] = AdministratorOnly(),
            [AuthorizationActions.Inventory.Adjust] = AdministratorOnly(),
            [AuthorizationActions.Payments.Charge] = AdministratorOnly(),
            [AuthorizationActions.Payments.Refund] = AdministratorOnly(),
            [AuthorizationActions.Shipments.Create] = Required(AuthorizationCapabilities.OrdersManageFulfillment),
            [AuthorizationActions.Shipments.Update] = Required(AuthorizationCapabilities.OrdersManageFulfillment),
            [AuthorizationActions.Shipments.Read] = Required(AuthorizationCapabilities.OrdersReadAny),
            [AuthorizationActions.Notifications.Read] = Scoped(
                AuthorizationCapabilities.NotificationsReadOwn,
                AuthorizationCapabilities.NotificationsManage),
            [AuthorizationActions.Notifications.Send] = Required(AuthorizationCapabilities.NotificationsManage),
            [AuthorizationActions.Reports.Read] = Required(AuthorizationCapabilities.ReportsRead),
            [AuthorizationActions.Uploads.Read] = Required(AuthorizationCapabilities.UploadsManage),
            [AuthorizationActions.Uploads.Create] = Required(AuthorizationCapabilities.UploadsManage),
            [AuthorizationActions.Realtime.Connect] = Required(AuthorizationCapabilities.RealtimeConnect)
        };

    private readonly string _policyVersion;

    public LocalAuthorizationDecisionService(LocalAuthorizationOptions? options = null)
    {
        _policyVersion = string.IsNullOrWhiteSpace(options?.PolicyVersion)
            ? LocalAuthorizationOptions.DefaultPolicyVersion
            : options.PolicyVersion.Trim();
    }

    public Task<AuthorizationDecision> AuthorizeAsync(
        AuthorizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (!Rules.TryGetValue(request.Action, out var rule))
            return Decision(false, DeniedUnknownAction);

        if (request.Principal.PrincipalId is null && request.Principal.CustomerId is null)
            return Decision(false, DeniedMissingPrincipal);

        if (request.Principal.Roles.Contains(AuthorizationRoles.Administrator))
            return Decision(true, AllowedAdministrator);

        var capabilities = EffectiveCapabilities(request.Principal);
        if (rule.AnyCapability is { } anyCapability && capabilities.Contains(anyCapability))
            return Decision(true, AllowedCapability);

        if (rule.OwnerCapability is { } ownerCapability && capabilities.Contains(ownerCapability))
        {
            if (request.Resource is null)
                return rule.AllowOwnWithoutResource
                    ? Decision(true, AllowedCapability)
                    : Decision(false, DeniedMissingResource);

            if (request.Principal.CustomerId is { } customerId
                && request.Resource.OwnerCustomerId == customerId)
                return Decision(true, AllowedOwner);

            return Decision(false, DeniedResourceOwnership);
        }

        if (rule.RequiredCapability is { } requiredCapability
            && capabilities.Contains(requiredCapability))
            return Decision(true, AllowedCapability);

        return Decision(false, DeniedCapability);
    }

    private IReadOnlySet<string> EffectiveCapabilities(PrincipalContext principal)
    {
        var capabilities = new HashSet<string>(principal.Permissions, StringComparer.OrdinalIgnoreCase);
        foreach (var role in principal.Roles)
        {
            if (RoleCapabilities.TryGetValue(role, out var roleCapabilities))
                capabilities.UnionWith(roleCapabilities);
        }

        return capabilities;
    }

    private Task<AuthorizationDecision> Decision(bool allowed, string reasonCode) =>
        Task.FromResult(new AuthorizationDecision(allowed, reasonCode, _policyVersion));

    private static ActionRule Required(string capability) =>
        new(RequiredCapability: capability);

    private static ActionRule Scoped(
        string ownerCapability,
        string? anyCapability = null,
        bool allowOwnWithoutResource = false) =>
        new(
            OwnerCapability: ownerCapability,
            AnyCapability: anyCapability,
            AllowOwnWithoutResource: allowOwnWithoutResource);

    private static ActionRule AdministratorOnly() => new();

    private static IReadOnlySet<string> Set(params string[] capabilities) =>
        new HashSet<string>(capabilities, StringComparer.OrdinalIgnoreCase);

    private sealed record ActionRule(
        string? RequiredCapability = null,
        string? OwnerCapability = null,
        string? AnyCapability = null,
        bool AllowOwnWithoutResource = false);
}
