using ESoft.Orders.Application;

namespace ESoft.Orders.Infrastructure.Checkout;

/// <summary>Deterministic local availability port until Inventory exposes its versioned checkout query.</summary>
public sealed class DeterministicCheckoutInventoryValidator : ICheckoutInventoryValidator
{
    public Task ValidateAsync(IReadOnlyCollection<CheckoutLineInput> lines, CancellationToken cancellationToken = default)
    {
        if (lines.Any(line => line.Quantity is < 1 or > 1000))
            throw new InvalidOperationException("One or more Cart lines are unavailable in the requested quantity.");
        return Task.CompletedTask;
    }
}
