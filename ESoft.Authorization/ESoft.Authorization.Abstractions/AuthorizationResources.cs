namespace ESoft.Authorization.Abstractions;

public static class AuthorizationResources
{
    public static ResourceReference Order(
        Guid orderId,
        Guid ownerCustomerId,
        string? status = null)
    {
        var attributes = new Dictionary<string, object?>();
        if (!string.IsNullOrWhiteSpace(status)) attributes["status"] = status;
        return new ResourceReference(
            AuthorizationResourceTypes.Order,
            orderId.ToString(),
            ownerCustomerId,
            attributes: attributes);
    }

    public static ResourceReference Cart(Guid customerId) =>
        new(
            AuthorizationResourceTypes.Cart,
            customerId.ToString(),
            ownerCustomerId: customerId);

    public static ResourceReference Customer(Guid customerId) =>
        new(
            AuthorizationResourceTypes.Customer,
            customerId.ToString(),
            ownerCustomerId: customerId);

    public static ResourceReference Address(
        Guid addressId,
        Guid ownerCustomerId) =>
        new(
            AuthorizationResourceTypes.Address,
            addressId.ToString(),
            ownerCustomerId: ownerCustomerId);

    public static ResourceReference Notification(Guid notificationId, Guid ownerCustomerId) =>
        new(
            AuthorizationResourceTypes.Notification,
            notificationId.ToString(),
            ownerCustomerId: ownerCustomerId);

    public static ResourceReference Administrative(string resourceType, string resourceId) =>
        new(resourceType, resourceId);
}
