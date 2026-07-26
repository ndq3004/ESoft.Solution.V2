using Microsoft.AspNetCore.Http;

namespace Esoft.Core.Api;

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers.Append("Referrer-Policy", "no-referrer");
        headers.Append("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
        headers.Append(
            "Content-Security-Policy",
            "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'");
        headers.Append("Cache-Control", "no-store");
        await next(context);
    }
}
