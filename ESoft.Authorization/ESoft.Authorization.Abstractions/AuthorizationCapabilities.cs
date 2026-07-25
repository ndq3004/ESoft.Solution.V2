namespace ESoft.Authorization.Abstractions;

/// <summary>
/// Granular capabilities granted directly or derived from coarse provider roles.
/// Unlike actions, own/any remains meaningful here because it describes scope.
/// </summary>
public static class AuthorizationCapabilities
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
    public const string RealtimeConnect = "realtime.connect";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [
            OrdersCreate, OrdersReadOwn, OrdersReadAny, OrdersManageFulfillment,
            CartManageOwn, CustomersManageOwn, CustomersReadAny, CatalogManage,
            PromotionsManage, NotificationsReadOwn, NotificationsManage,
            ReportsRead, UploadsManage, RealtimeConnect
        ],
        StringComparer.OrdinalIgnoreCase);
}
