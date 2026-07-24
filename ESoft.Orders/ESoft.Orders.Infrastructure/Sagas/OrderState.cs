using MassTransit;

namespace ESoft.Orders.Infrastructure.Sagas;

public sealed class OrderState : SagaStateMachineInstance, ISagaVersion
{
    public Guid CorrelationId { get; set; }

    public int Version { get; set; }

    public string CurrentState { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public string ShipToAddress { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public string Currency { get; set; } = "USD";

    public Guid? PaymentId { get; set; }

    public Guid? ShipmentId { get; set; }

    public string? FailureReason { get; set; }
}
