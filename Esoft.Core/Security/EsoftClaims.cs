using ESoft.Authorization.Abstractions;

namespace Esoft.Core.Security;

public static class EsoftClaims
{
    public const string InternalPrincipalId = "esoft_principal_id";
    public const string CustomerId = "esoft_customer_id";
    public const string TenantId = "esoft_tenant_id";
    public const string Permission = "permissions";
    public const string Role = "roles";
}

public static class EsoftRoles
{
    public const string Customer = AuthorizationRoles.Customer;
    public const string Administrator = AuthorizationRoles.Administrator;
    public const string Support = AuthorizationRoles.Support;
    public const string Fulfillment = AuthorizationRoles.Fulfillment;
    public const string Reporting = AuthorizationRoles.Reporting;
}

public static class EsoftPermissions
{
    public const string OrdersCreate = AuthorizationCapabilities.OrdersCreate;
    public const string OrdersReadOwn = AuthorizationCapabilities.OrdersReadOwn;
    public const string OrdersReadAny = AuthorizationCapabilities.OrdersReadAny;
    public const string OrdersManageFulfillment = AuthorizationCapabilities.OrdersManageFulfillment;
    public const string CartManageOwn = AuthorizationCapabilities.CartManageOwn;
    public const string CustomersManageOwn = AuthorizationCapabilities.CustomersManageOwn;
    public const string CustomersReadAny = AuthorizationCapabilities.CustomersReadAny;
    public const string CatalogManage = AuthorizationCapabilities.CatalogManage;
    public const string PromotionsManage = AuthorizationCapabilities.PromotionsManage;
    public const string NotificationsReadOwn = AuthorizationCapabilities.NotificationsReadOwn;
    public const string NotificationsManage = AuthorizationCapabilities.NotificationsManage;
    public const string ReportsRead = AuthorizationCapabilities.ReportsRead;
    public const string UploadsManage = AuthorizationCapabilities.UploadsManage;
    public const string RealtimeConnect = AuthorizationCapabilities.RealtimeConnect;

    public static IReadOnlySet<string> All => AuthorizationCapabilities.All;
}

public static class EsoftPolicies
{
    public const string OrdersCreate = EsoftPermissions.OrdersCreate;
    public const string OrdersRead = AuthorizationActions.Orders.Read;
    public const string CartRead = AuthorizationActions.Carts.Read;
    public const string CartModify = AuthorizationActions.Carts.Modify;
    public const string CartManageOwn = EsoftPermissions.CartManageOwn;
    public const string CustomersCreate = AuthorizationActions.Customers.Create;
    public const string CustomersRead = AuthorizationActions.Customers.Read;
    public const string CustomersUpdate = AuthorizationActions.Customers.Update;
    public const string CustomersManageOwn = EsoftPermissions.CustomersManageOwn;
    public const string CatalogIndex = AuthorizationActions.Catalog.Index;
    public const string CatalogManage = EsoftPermissions.CatalogManage;
    public const string PromotionsManage = EsoftPermissions.PromotionsManage;
    public const string NotificationsRead = AuthorizationActions.Notifications.Read;
    public const string NotificationsManage = EsoftPermissions.NotificationsManage;
    public const string UploadsRead = AuthorizationActions.Uploads.Read;
    public const string UploadsCreate = AuthorizationActions.Uploads.Create;
    public const string UploadsManage = EsoftPermissions.UploadsManage;
    public const string RealtimeConnect = AuthorizationActions.Realtime.Connect;
}
