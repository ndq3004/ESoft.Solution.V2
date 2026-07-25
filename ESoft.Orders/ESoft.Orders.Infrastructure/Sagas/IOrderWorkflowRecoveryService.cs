namespace ESoft.Orders.Infrastructure.Sagas;

public interface IOrderWorkflowRecoveryService
{
    Task<WorkflowRecoveryResult> RecoverAsync(
        Guid orderId,
        Guid? actorId,
        string actorType,
        string reason,
        CancellationToken cancellationToken);

    Task<int> ReconcileOverdueAsync(CancellationToken cancellationToken);
}

public sealed record WorkflowRecoveryResult(
    Guid OrderId,
    string PreviousState,
    string RecoveryAction,
    int Attempt);
