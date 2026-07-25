namespace ESoft.Orders.Infrastructure.Sagas;

public sealed class OrderWorkflowRecoveryRecord
{
    public Guid Id { get; init; }
    public Guid OrderId { get; init; }
    public string PreviousState { get; init; } = null!;
    public string Action { get; init; } = null!;
    public string Reason { get; init; } = null!;
    public Guid? ActorId { get; init; }
    public string ActorType { get; init; } = null!;
    public Guid MessageId { get; init; }
    public DateTimeOffset OccurredAtUtc { get; init; }
}
