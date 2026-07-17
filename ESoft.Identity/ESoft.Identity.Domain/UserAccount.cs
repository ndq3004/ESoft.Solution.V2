namespace ESoft.Identity.Domain;

public sealed class UserAccount
{
    public UserAccount(Guid id, string email, string displayName, string passwordHash)
    {
        if (id == Guid.Empty) throw new ArgumentException("User ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash is required.", nameof(passwordHash));

        Id = id;
        Email = email.Trim().ToLowerInvariant();
        DisplayName = displayName.Trim();
        PasswordHash = passwordHash;
    }

    public Guid Id { get; }
    public string Email { get; }
    public string DisplayName { get; }
    public string PasswordHash { get; }
}

public interface IUserAccountRepository
{
    Task<UserAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<UserAccount?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task AddAsync(UserAccount account, CancellationToken cancellationToken = default);
}
