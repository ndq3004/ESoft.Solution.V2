using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.RateLimiting;
using Esoft.Core.Security;

namespace Esoft.Core.Api;

public static class EsoftApiExtensions
{
    public static IServiceCollection AddEsoftApiFoundation(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        });
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddHttpContextAccessor();
        services.AddSingleton<IAuditEventWriter, StructuredAuditEventWriter>();
        services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = configuration?.GetValue<long?>(
                "Operational:Limits:MultipartBodyBytes") ?? 10 * 1024 * 1024;
            options.ValueLengthLimit = configuration?.GetValue<int?>(
                "Operational:Limits:FormValueCharacters") ?? 64 * 1024;
        });
        services.Configure<KestrelServerOptions>(options =>
        {
            options.Limits.MaxRequestBodySize = configuration?.GetValue<long?>(
                "Operational:Limits:RequestBodyBytes") ?? 10 * 1024 * 1024;
            options.Limits.MaxRequestHeadersTotalSize = configuration?.GetValue<int?>(
                "Operational:Limits:RequestHeadersBytes") ?? 16 * 1024;
        });
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                var problemDetails = context.HttpContext.RequestServices
                    .GetRequiredService<IProblemDetailsService>();
                await problemDetails.TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Request rate limit exceeded.",
                        Detail = "Retry after the current rate-limit window has elapsed.",
                        Type = "https://httpstatuses.com/429"
                    }
                });
            };
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var principalId = context.User.FindFirst(EsoftClaims.CustomerId)?.Value
                    ?? context.User.FindFirst(EsoftClaims.InternalPrincipalId)?.Value
                    ?? context.User.FindFirst("sub")?.Value;
                var partitionKey = !string.IsNullOrWhiteSpace(principalId)
                    ? $"principal:{principalId}"
                    : context.Connection.RemoteIpAddress is { } address
                        ? $"ip:{address}"
                        : "anonymous:unknown";
                return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ =>
                    new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = configuration?.GetValue<int?>(
                            "Operational:RateLimiting:PermitLimit") ?? 120,
                        Window = TimeSpan.FromSeconds(configuration?.GetValue<int?>(
                            "Operational:RateLimiting:WindowSeconds") ?? 60),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });
        });
        services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Request validation failed.",
                Type = "https://httpstatuses.com/400"
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            problem.Extensions["correlationId"] = context.HttpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
            return new BadRequestObjectResult(problem);
        });
        return services;
    }

    public static WebApplication UseEsoftApiFoundation(this WebApplication app)
    {
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<RequestTelemetryMiddleware>();
        app.UseStatusCodePages(async statusCodeContext =>
        {
            var response = statusCodeContext.HttpContext.Response;
            if (response.HasStarted || response.ContentLength is > 0 || !string.IsNullOrEmpty(response.ContentType)) return;
            var service = statusCodeContext.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
            await service.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = statusCodeContext.HttpContext,
                ProblemDetails = new ProblemDetails
                {
                    Status = response.StatusCode,
                    Title = ReasonPhrases.GetReasonPhrase(response.StatusCode),
                    Type = $"https://httpstatuses.com/{response.StatusCode}"
                }
            });
        });
        app.UseExceptionHandler();
        return app;
    }

    public static WebApplication UseEsoftRateLimiting(this WebApplication app)
    {
        app.UseRateLimiter();
        return app;
    }
}
