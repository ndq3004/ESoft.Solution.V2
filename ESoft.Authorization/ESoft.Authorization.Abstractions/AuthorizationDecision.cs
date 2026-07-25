namespace ESoft.Authorization.Abstractions;

public sealed record AuthorizationDecision
{
    public AuthorizationDecision(bool allowed, string reasonCode, string policyVersion)
    {
        if (string.IsNullOrWhiteSpace(reasonCode))
            throw new ArgumentException("Reason code is required.", nameof(reasonCode));
        if (string.IsNullOrWhiteSpace(policyVersion))
            throw new ArgumentException("Policy version is required.", nameof(policyVersion));

        Allowed = allowed;
        ReasonCode = reasonCode.Trim();
        PolicyVersion = policyVersion.Trim();
    }

    public bool Allowed { get; }
    public string ReasonCode { get; }
    public string PolicyVersion { get; }
}
