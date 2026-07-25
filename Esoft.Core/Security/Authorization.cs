using ESoft.Authorization.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;

namespace Esoft.Core.Security;

public sealed record AuthorizationActionRequirement(string Action) : IAuthorizationRequirement;

internal sealed class AuthorizationActionHandler(
    IAuthorizationDecisionService decisionService,
    IPrincipalContextFactory principalContextFactory,
    ILogger<AuthorizationActionHandler> logger)
    : AuthorizationHandler<AuthorizationActionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AuthorizationActionRequirement requirement)
    {
        AuthorizationDecision decision;
        try
        {
            var principal = principalContextFactory.Create(context.User);
            var resource = context.Resource as ResourceReference;
            decision = await decisionService.AuthorizeAsync(
                new AuthorizationRequest(principal, requirement.Action, resource));
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Authorization evaluator failed for action {AuthorizationAction}.",
                requirement.Action);
            context.Fail(new AuthorizationFailureReason(this, "DENIED_EVALUATOR_FAILURE"));
            return;
        }

        if (decision.Allowed)
        {
            context.Succeed(requirement);
            return;
        }

        context.Fail(new AuthorizationFailureReason(this, decision.ReasonCode));
    }
}
