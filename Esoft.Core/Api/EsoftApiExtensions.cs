using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace Esoft.Core.Api;

public static class EsoftApiExtensions
{
    public static IServiceCollection AddEsoftApiFoundation(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        });
        services.AddExceptionHandler<GlobalExceptionHandler>();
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
        app.UseMiddleware<CorrelationIdMiddleware>();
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
}
