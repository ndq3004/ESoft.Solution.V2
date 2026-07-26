using Microsoft.AspNetCore.Http;

namespace Esoft.Core.Api;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var supplied) && !string.IsNullOrWhiteSpace(supplied)
            ? Normalize(supplied.ToString())
            : Guid.NewGuid().ToString("N");
        context.TraceIdentifier = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        await next(context);
    }

    private static string Normalize(string supplied) =>
        supplied.Length <= 64 && supplied.All(character => char.IsLetterOrDigit(character) || character is '-' or '_')
            ? supplied
            : Guid.NewGuid().ToString("N");
}
