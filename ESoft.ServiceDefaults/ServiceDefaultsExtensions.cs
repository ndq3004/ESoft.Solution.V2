using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;

namespace ESoft.ServiceDefaults;

public static class ServiceDefaultsExtensions
{
    public static TBuilder AddESoftServiceDefaults<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddESoftStructuredLogging();
        builder.Services.AddHealthChecks();
        builder.Services.AddESoftOpenTelemetry(builder.Configuration);
        builder.Services.AddServiceDiscovery();
        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.ConfigureHttpClient(client => client.Timeout = Timeout.InfiniteTimeSpan);
            http.AddServiceDiscovery();
            http.AddStandardResilienceHandler(options =>
            {
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(
                    Math.Clamp(builder.Configuration.GetValue(
                        "Operational:HttpResilience:TotalTimeoutSeconds", 30), 1, 300));
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(
                    Math.Clamp(builder.Configuration.GetValue(
                        "Operational:HttpResilience:AttemptTimeoutSeconds", 10), 1, 60));
                options.Retry.MaxRetryAttempts = Math.Clamp(builder.Configuration.GetValue(
                    "Operational:HttpResilience:RetryMaxAttempts", 3), 1, 10);
                options.Retry.Delay = TimeSpan.FromMilliseconds(
                    Math.Clamp(builder.Configuration.GetValue(
                        "Operational:HttpResilience:RetryDelayMilliseconds", 500), 10, 30_000));
                options.Retry.BackoffType = DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;
                options.Retry.DisableForUnsafeHttpMethods();
            });
        });
        return builder;
    }

    public static Uri GetESoftServiceUri(
        this IConfiguration configuration,
        string serviceName,
        string preferredSchemes = "https+http")
    {
        var configured = configuration[$"Services:{serviceName}"];
        if (Uri.TryCreate(configured, UriKind.Absolute, out var uri))
            return uri;

        return new Uri($"{preferredSchemes}://{serviceName.ToLowerInvariant()}");
    }

    private static ILoggingBuilder AddESoftStructuredLogging(this ILoggingBuilder logging)
    {
        logging.ClearProviders();
        logging.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
            options.UseUtcTimestamp = true;
        });
        return logging;
    }
}
