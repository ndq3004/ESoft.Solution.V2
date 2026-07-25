namespace ESoft.Contracts.Common.V1;

public sealed record MessageActor(
    Guid PrincipalId,
    string ActorType,
    Guid? CustomerId = null,
    Guid? TenantId = null);
