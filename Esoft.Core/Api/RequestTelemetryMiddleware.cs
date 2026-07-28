using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ESoft.ServiceDefaults;

namespace Esoft.Core.Api;

public sealed class RequestTelemetryMiddleware(
    RequestDelegate next,
    OperationalTelemetry telemetry,
    ILogger<RequestTelemetryMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        var customerId = context.User.FindFirst("customer_id")?.Value
            ?? context.User.FindFirst("sub")?.Value;
        using var activity = telemetry.ActivitySource.StartActivity(
            $"{context.Request.Method} {context.Request.Path}", ActivityKind.Server);
        activity?.SetTag("http.request.method", context.Request.Method);
        activity?.SetTag("url.path", context.Request.Path.Value);
        activity?.SetTag("esoft.correlation_id", correlationId);
        if (customerId is not null)
            activity?.SetTag("enduser.id", customerId);

        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId,
            ["TraceId"] = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier,
            ["CustomerId"] = customerId
        });

        var started = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            var tags = new TagList
            {
                { "http.request.method", context.Request.Method },
                { "http.response.status_code", context.Response.StatusCode }
            };
            telemetry.Requests.Add(1, tags);
            telemetry.DurationMilliseconds.Record(elapsed, tags);
            if (context.Response.StatusCode >= 500)
                telemetry.Failures.Add(1, tags);
            activity?.SetTag("http.response.status_code", context.Response.StatusCode);
            logger.LogInformation(
                "HTTP {Method} {Path} returned {StatusCode} in {ElapsedMilliseconds:F1} ms",
                context.Request.Method,
                context.Request.Path.Value,
                context.Response.StatusCode,
                elapsed);
        }
    }
}
