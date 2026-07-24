namespace ESoft.Shippings.Worker.Domain;

public enum ShipmentStatus { Created, Shipped, Delivered, Failed }

public sealed class Shipment
{
    private readonly List<ShipmentStatusHistory> _statusHistory = [];
    private readonly List<ShipmentPackage> _packages = [];
    private Shipment() { }
    public Shipment(Guid orderId, string shipToAddress)
    {
        Id = Guid.NewGuid(); OrderId = orderId; ShipToAddress = shipToAddress.Trim();
        Carrier = "DemoCarrier"; ServiceLevel = "Standard"; TrackingReference = $"ES-{Id:N}";
        Status = ShipmentStatus.Created; CreatedAtUtc = UpdatedAtUtc = DateTimeOffset.UtcNow;
        _statusHistory.Add(ShipmentStatusHistory.Create(Id, Status, CreatedAtUtc));
    }
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public string ShipToAddress { get; private set; } = null!;
    public string Carrier { get; private set; } = null!;
    public string ServiceLevel { get; private set; } = null!;
    public string TrackingReference { get; private set; } = null!;
    public ShipmentStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long ConcurrencyVersion { get; private set; } = 1;
    public IReadOnlyCollection<ShipmentStatusHistory> StatusHistory => _statusHistory;
    public IReadOnlyCollection<ShipmentPackage> Packages => _packages;
}

public sealed class ShipmentPackage
{
    private ShipmentPackage() { }
    public Guid Id { get; private set; }
    public Guid ShipmentId { get; private set; }
    public decimal? WeightKg { get; private set; }
    public decimal? LengthCm { get; private set; }
    public decimal? WidthCm { get; private set; }
    public decimal? HeightCm { get; private set; }
}

public sealed class ShipmentStatusHistory
{
    private ShipmentStatusHistory() { }
    public Guid Id { get; private set; }
    public Guid ShipmentId { get; private set; }
    public ShipmentStatus Status { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    internal static ShipmentStatusHistory Create(Guid shipmentId, ShipmentStatus status, DateTimeOffset at) =>
        new() { Id = Guid.NewGuid(), ShipmentId = shipmentId, Status = status, OccurredAtUtc = at };
}
