using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ESoft.ServiceDefaults;

internal static class OpenTelemetryExtensions
{
    public static IServiceCollection AddESoftOpenTelemetry(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<OperationalTelemetry>();
        var exportOtlp = configuration.GetValue<bool>("Operational:Telemetry:OtlpEnabled") ||
            !string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

        services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(
                configuration["OTEL_SERVICE_NAME"] ?? "esoft-service"))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(OperationalTelemetry.SourceName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();
                if (exportOtlp)
                    tracing.AddOtlpExporter();
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(OperationalTelemetry.SourceName)
                    .AddMeter("ESoft.Orders.Workflow")
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();
                if (exportOtlp)
                    metrics.AddOtlpExporter();
            });
        return services;
    }
}
