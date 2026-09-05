namespace ESoft.CRM.Domain.Entities;
public sealed class WishlistEventReceipt : BaseEntity
{
    private WishlistEventReceipt() { }
    public WishlistEventReceipt(Guid messageId, string eventType) { Id=messageId; EventType=eventType; ReceivedAtUtc=DateTimeOffset.UtcNow; }
    public override Guid Id { get; set; }
    public string EventType { get; private set; } = string.Empty;
    public DateTimeOffset ReceivedAtUtc { get; private set; }
}
