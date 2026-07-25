namespace ESoft.Identity.Domain;

public sealed class ExternalIdentity
{
    private ExternalIdentity() { }

    public ExternalIdentity(
        Guid id,
        string provider,
        string issuer,
        string subject,
        string? email,
        string? displayName,
        Guid internalPrincipalId,
        Guid? customerId,
        DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Identity ID is required.", nameof(id));
        if (internalPrincipalId == Guid.Empty) throw new ArgumentException("Internal principal ID is required.", nameof(internalPrincipalId));
        if (string.IsNullOrWhiteSpace(provider)) throw new ArgumentException("Provider is required.", nameof(provider));
        if (string.IsNullOrWhiteSpace(issuer)) throw new ArgumentException("Issuer is required.", nameof(issuer));
        if (string.IsNullOrWhiteSpace(subject)) throw new ArgumentException("Subject is required.", nameof(subject));

        Id = id;
        Provider = provider.Trim();
        Issuer = issuer.TrimEnd('/');
        Subject = subject.Trim();
        Email = NormalizeEmail(email);
        DisplayName = displayName?.Trim();
        InternalPrincipalId = internalPrincipalId;
        CustomerId = customerId;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
        ConcurrencyVersion = 1;
    }

    public Guid Id { get; private set; }
    public string Provider { get; private set; } = null!;
    public string Issuer { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? DisplayName { get; private set; }
    public Guid InternalPrincipalId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long ConcurrencyVersion { get; private set; }

    public void RefreshProfile(string? email, string? displayName, DateTimeOffset now)
    {
        Email = NormalizeEmail(email);
        DisplayName = displayName?.Trim();
        UpdatedAtUtc = now;
        ConcurrencyVersion++;
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAtUtc = now;
        ConcurrencyVersion++;
    }

    private static string? NormalizeEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
}

public interface IExternalIdentityRepository
{
    Task<ExternalIdentity?> GetAsync(string issuer, string subject, CancellationToken cancellationToken = default);
    Task AddAsync(ExternalIdentity identity, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
