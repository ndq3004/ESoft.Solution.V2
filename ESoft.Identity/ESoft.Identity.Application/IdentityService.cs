using ESoft.Identity.Domain;

namespace ESoft.Identity.Application;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public sealed class IdentityService(IUserAccountRepository repository, IPasswordHasher passwordHasher)
{
    public async Task<UserAccountResult> RegisterAsync(RegisterUser input, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(input.Password) || input.Password.Length < 8)
            throw new ArgumentException("Password must contain at least eight characters.", nameof(input));
        if (await repository.GetByEmailAsync(input.Email.Trim().ToLowerInvariant(), cancellationToken) is not null)
            throw new InvalidOperationException("An account with this email already exists.");

        var account = new UserAccount(Guid.NewGuid(), input.Email, input.DisplayName, passwordHasher.Hash(input.Password));
        await repository.AddAsync(account, cancellationToken);
        return ToResult(account);
    }

    public async Task<UserAccountResult?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var account = await repository.GetByIdAsync(id, cancellationToken);
        return account is null ? null : ToResult(account);
    }

    public async Task<bool> VerifyCredentialsAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var account = await repository.GetByEmailAsync(email.Trim().ToLowerInvariant(), cancellationToken);
        return account is not null && passwordHasher.Verify(password, account.PasswordHash);
    }

    private static UserAccountResult ToResult(UserAccount account) => new(account.Id, account.Email, account.DisplayName);
}

public sealed record RegisterUser(string Email, string DisplayName, string Password);
public sealed record UserAccountResult(Guid Id, string Email, string DisplayName);
