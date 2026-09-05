namespace ESoft.CRM.Domain.Entities;
public sealed class WishlistNotificationOutbox : BaseEntity
{
    private WishlistNotificationOutbox() { }
    public WishlistNotificationOutbox(Guid customerId, Guid wishlistItemId, string conditionKey, string recipient, string subject, string body)
    { Id=Guid.NewGuid(); CustomerId=customerId; WishlistItemId=wishlistItemId; ConditionKey=conditionKey; Recipient=recipient; Subject=subject; Body=body; Status="Pending"; CreatedAtUtc=DateTimeOffset.UtcNow; NextAttemptAtUtc=CreatedAtUtc; }
    public override Guid Id { get; set; }
    public Guid CustomerId { get; private set; } public Guid WishlistItemId { get; private set; }
    public string ConditionKey { get; private set; }=string.Empty; public string Recipient { get; private set; }=string.Empty;
    public string Subject { get; private set; }=string.Empty; public string Body { get; private set; }=string.Empty;
    public string Status { get; private set; }=string.Empty; public int Attempts { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; } public DateTimeOffset NextAttemptAtUtc { get; private set; }
    public DateTimeOffset? SentAtUtc { get; private set; } public string? FailureReason { get; private set; }
    public void MarkSent(){Status="Sent";SentAtUtc=DateTimeOffset.UtcNow;FailureReason=null;}
    public void MarkSuppressed(){Status="Suppressed";FailureReason="Consent or subscription is no longer active.";}
    public void MarkFailed(string reason){Attempts++;Status=Attempts>=5?"Failed":"Pending";FailureReason=reason.Length>500?reason[..500]:reason;NextAttemptAtUtc=DateTimeOffset.UtcNow.AddMinutes(Math.Min(Attempts*2,30));}
}
