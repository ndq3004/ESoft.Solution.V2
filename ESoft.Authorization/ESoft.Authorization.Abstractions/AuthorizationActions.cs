namespace ESoft.Authorization.Abstractions;

/// <summary>
/// Provider-neutral operations understood by ESoft authorization policies.
/// Actions describe an operation only; ownership and cross-customer access are
/// evaluated from principal, resource and contextual data.
/// </summary>
public static class AuthorizationActions
{
    public static class Orders
    {
        public const string Create = "orders.create";
        public const string Read = "orders.read";
        public const string Cancel = "orders.cancel";
        public const string Refund = "orders.refund";
        public const string Fulfill = "orders.fulfill";
    }

    public static class Carts
    {
        public const string Read = "carts.read";
        public const string Modify = "carts.modify";
    }

    public static class Customers
    {
        public const string Read = "customers.read";
        public const string Create = "customers.create";
        public const string Update = "customers.update";
    }

    public static class Catalog
    {
        public const string Read = "catalog.read";
        public const string Index = "catalog.index";
        public const string Manage = "catalog.manage";
    }

    public static class Promotions
    {
        public const string Evaluate = "promotions.evaluate";
        public const string Manage = "promotions.manage";
    }

    public static class Inventory
    {
        public const string Reserve = "inventory.reserve";
        public const string Release = "inventory.release";
        public const string Adjust = "inventory.adjust";
    }

    public static class Payments
    {
        public const string Charge = "payments.charge";
        public const string Refund = "payments.refund";
    }

    public static class Shipments
    {
        public const string Create = "shipments.create";
        public const string Update = "shipments.update";
        public const string Read = "shipments.read";
    }

    public static class Notifications
    {
        public const string Read = "notifications.read";
        public const string Send = "notifications.send";
    }

    public static class Reports
    {
        public const string Read = "reports.read";
    }

    public static class Uploads
    {
        public const string Read = "uploads.read";
        public const string Create = "uploads.create";
    }

    public static class Realtime
    {
        public const string Connect = "realtime.connect";
    }

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [
            Orders.Create, Orders.Read, Orders.Cancel, Orders.Refund, Orders.Fulfill,
            Carts.Read, Carts.Modify,
            Customers.Read, Customers.Create, Customers.Update,
            Catalog.Read, Catalog.Index, Catalog.Manage,
            Promotions.Evaluate, Promotions.Manage,
            Inventory.Reserve, Inventory.Release, Inventory.Adjust,
            Payments.Charge, Payments.Refund,
            Shipments.Create, Shipments.Update, Shipments.Read,
            Notifications.Read, Notifications.Send,
            Reports.Read,
            Uploads.Read, Uploads.Create,
            Realtime.Connect
        ],
        StringComparer.OrdinalIgnoreCase);
}
