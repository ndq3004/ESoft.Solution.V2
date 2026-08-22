using Microsoft.Extensions.Options;

namespace ESoft.Shippings.Worker.Application;

public sealed class ShippingDemoOptions
{
    public bool Enabled { get; set; } = true;
    public string FailureAddressToken { get; set; } = "DEMO-SHIPPING-FAIL";
    public string FailureReason { get; set; } = "Shipment rejected by the configured demo scenario.";
}

public interface IShippingCarrierAdapter
{
    Task CreateShipmentAsync(string shipToAddress, CancellationToken cancellationToken);
}

public sealed class DeterministicShippingCarrierAdapter(IOptions<ShippingDemoOptions> options) : IShippingCarrierAdapter
{
    public Task CreateShipmentAsync(string shipToAddress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = options.Value;
        if (settings.Enabled && !string.IsNullOrWhiteSpace(settings.FailureAddressToken) &&
            shipToAddress.Contains(settings.FailureAddressToken, StringComparison.OrdinalIgnoreCase))
            throw new ShippingRejectedException(settings.FailureReason);
        return Task.CompletedTask;
    }
}

public sealed class ShippingRejectedException(string message) : Exception(message);
