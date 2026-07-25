namespace ESoft.Authorization.Abstractions;

public interface IAuthorizationDecisionService
{
    Task<AuthorizationDecision> AuthorizeAsync(
        AuthorizationRequest request,
        CancellationToken cancellationToken = default);
}
