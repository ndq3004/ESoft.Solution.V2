using Microsoft.Extensions.Options;

namespace ESoft.Payments.Service.Application;

public sealed class PaymentDemoOptions
{
    public bool Enabled { get; set; } = true;
    public decimal? RejectAmount { get; set; }
    public string RejectionReason { get; set; } = "Payment rejected by the configured demo scenario.";
}

public interface IPaymentAuthorizationAdapter
{
    Task AuthorizeAsync(decimal amount, string currency, CancellationToken cancellationToken);
}

public sealed class DeterministicPaymentAuthorizationAdapter(IOptions<PaymentDemoOptions> options) : IPaymentAuthorizationAdapter
{
    public Task AuthorizeAsync(decimal amount, string currency, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = options.Value;
        if (settings.Enabled && settings.RejectAmount is { } rejected && amount == rejected)
            throw new PaymentRejectedException(settings.RejectionReason);
        return Task.CompletedTask;
    }
}

public sealed class PaymentRejectedException(string message) : Exception(message);
