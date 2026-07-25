using ESoft.Identity.Domain;

namespace ESoft.Identity.Application;

public sealed class IdentityMappingService(IExternalIdentityRepository repository)
{
    public async Task<IdentityMappingResult?> ResolveAsync(
        string issuer,
        string subject,
        CancellationToken cancellationToken = default)
    {
        var identity = await repository.GetAsync(issuer, subject, cancellationToken);
        return identity is null || !identity.IsActive ? null : ToResult(identity);
    }

    public async Task<IdentityMappingResult> ProvisionCustomerAsync(
        ExternalPrincipalInput input,
        CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetAsync(input.Issuer, input.Subject, cancellationToken);
        if (existing is not null)
        {
            if (!existing.IsActive) throw new InvalidOperationException("The identity mapping is inactive.");
            existing.RefreshProfile(input.Email, input.DisplayName, DateTimeOffset.UtcNow);
            await repository.SaveChangesAsync(cancellationToken);
            return ToResult(existing);
        }

        var identity = new ExternalIdentity(
            Guid.NewGuid(),
            input.Provider,
            input.Issuer,
            input.Subject,
            input.Email,
            input.DisplayName,
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);
        await repository.AddAsync(identity, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResult(identity);
    }

    private static IdentityMappingResult ToResult(ExternalIdentity identity) =>
        new(identity.InternalPrincipalId, identity.CustomerId, identity.Email, identity.DisplayName);
}

public sealed record ExternalPrincipalInput(
    string Provider,
    string Issuer,
    string Subject,
    string? Email,
    string? DisplayName);

public sealed record IdentityMappingResult(
    Guid InternalPrincipalId,
    Guid? CustomerId,
    string? Email,
    string? DisplayName);
