namespace ESoft.Orders.Infrastructure.Sagas;

public sealed class OrderWorkflowOptions
{
    public TimeSpan InventoryTimeout { get; set; } = TimeSpan.FromMinutes(2);
    public TimeSpan PaymentTimeout { get; set; } = TimeSpan.FromMinutes(3);
    public TimeSpan ShippingTimeout { get; set; } = TimeSpan.FromMinutes(10);
    public TimeSpan ReconciliationInterval { get; set; } = TimeSpan.FromMinutes(1);
    public int MaximumRecoveryAttempts { get; set; } = 3;
}
