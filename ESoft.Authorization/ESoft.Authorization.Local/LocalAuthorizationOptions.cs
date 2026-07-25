namespace ESoft.Authorization.Local;

public sealed record LocalAuthorizationOptions
{
    public const string DefaultPolicyVersion = "p3.1-local-v1";

    public string PolicyVersion { get; init; } = DefaultPolicyVersion;
}
