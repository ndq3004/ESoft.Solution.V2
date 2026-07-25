namespace Esoft.Core.Security;

public static class EsoftClaims
{
    public const string InternalPrincipalId = "esoft_principal_id";
    public const string CustomerId = "esoft_customer_id";
    public const string Permission = "permissions";
    public const string Role = "roles";
}

public static class EsoftRoles
{
    public const string Customer = "Customer";
    public const string Administrator = "Administrator";
    public const string Support = "Support";
    public const string Fulfillment = "Fulfillment";
    public const string Reporting = "Reporting";
}

public static class EsoftPermissions
{
    public const string OrdersCreate = "orders.create";
    public const string OrdersReadOwn = "orders.read.own";
    public const string OrdersReadAny = "orders.read.any";
    public const string OrdersManageFulfillment = "orders.manage.fulfillment";
    public const string CartManageOwn = "cart.manage.own";
    public const string CustomersManageOwn = "customers.manage.own";
    public const string CustomersReadAny = "customers.read.any";
    public const string CatalogManage = "catalog.manage";
    public const string PromotionsManage = "promotions.manage";
    public const string NotificationsReadOwn = "notifications.read.own";
    public const string NotificationsManage = "notifications.manage";
    public const string ReportsRead = "reports.read";
    public const string UploadsManage = "uploads.manage";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        OrdersCreate, OrdersReadOwn, OrdersReadAny, OrdersManageFulfillment,
        CartManageOwn, CustomersManageOwn, CustomersReadAny, CatalogManage,
        PromotionsManage, NotificationsReadOwn, NotificationsManage, ReportsRead,
        UploadsManage
    };
}

public static class EsoftPolicies
{
    public const string OrdersCreate = EsoftPermissions.OrdersCreate;
    public const string OrdersRead = "orders.read";
    public const string CartManageOwn = EsoftPermissions.CartManageOwn;
    public const string CustomersManageOwn = EsoftPermissions.CustomersManageOwn;
    public const string CatalogManage = EsoftPermissions.CatalogManage;
    public const string PromotionsManage = EsoftPermissions.PromotionsManage;
    public const string NotificationsRead = "notifications.read";
    public const string NotificationsManage = EsoftPermissions.NotificationsManage;
    public const string UploadsManage = EsoftPermissions.UploadsManage;
}
