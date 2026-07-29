using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;

internal static class SharedSecurityConfigurationExtensions
{
    private static readonly string[] AuthenticationKeys =
    [
        "Authority",
        "Issuer",
        "Audience",
        "RequireHttpsMetadata",
        "ClockSkewSeconds"
    ];

    private static readonly string[] AuthorizationKeys =
    [
        "Mode",
        "PolicyVersion",
        "CacheDurationSeconds"
    ];

    public static IResourceBuilder<ProjectResource> WithSharedSecurityConfiguration(
        this IResourceBuilder<ProjectResource> project,
        IConfiguration configuration,
        string serviceName)
    {
        ApplySection(project, configuration, serviceName, "Authentication", AuthenticationKeys);
        ApplySection(project, configuration, serviceName, "Authorization", AuthorizationKeys);
        return project;
    }

    private static void ApplySection(
        IResourceBuilder<ProjectResource> project,
        IConfiguration configuration,
        string serviceName,
        string section,
        IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            var value = configuration[$"AppHost:Services:{serviceName}:{section}:{key}"]
                ?? configuration[$"AppHost:SharedSecurity:{section}:{key}"];

            if (!string.IsNullOrWhiteSpace(value))
                project.WithEnvironment($"{section}__{key}", value);
        }
    }
}
