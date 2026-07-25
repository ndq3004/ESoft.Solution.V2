namespace ESoft.Authorization.Abstractions;

public static class AuthorizationResourceTypes
{
    public const string Order = "order";
    public const string Cart = "cart";
    public const string Customer = "customer";
    public const string Address = "address";
    public const string Product = "product";
    public const string Promotion = "promotion";
    public const string InventoryItem = "inventory-item";
    public const string Payment = "payment";
    public const string Shipment = "shipment";
    public const string Notification = "notification";
    public const string Report = "report";
    public const string Upload = "upload";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [
            Order, Cart, Customer, Address, Product, Promotion, InventoryItem,
            Payment, Shipment, Notification, Report, Upload
        ],
        StringComparer.OrdinalIgnoreCase);
}
