using Esoft.Core.Api;
using Microsoft.AspNetCore.Http;

namespace ESoft.P6.Tests;

public sealed class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task NonGuidInputIsCanonicalizedBeforeNextMiddleware()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "safe-but-not-guid_123";
        string? observedTrace = null;
        string? observedHeader = null;
        var middleware = new CorrelationIdMiddleware(nextContext =>
        {
            observedTrace = nextContext.TraceIdentifier;
            observedHeader = nextContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(Guid.TryParse(observedTrace, out var canonical));
        Assert.Equal(canonical.ToString("D"), observedTrace);
        Assert.Equal(observedTrace, observedHeader);
    }

    [Fact]
    public async Task SuppliedGuidUsesOneCanonicalFormatBeforeNextMiddleware()
    {
        var supplied = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = supplied.ToString("N").ToUpperInvariant();
        string? observedTrace = null;
        var middleware = new CorrelationIdMiddleware(nextContext =>
        {
            observedTrace = nextContext.TraceIdentifier;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.Equal(supplied.ToString("D"), observedTrace);
        Assert.Equal(observedTrace, context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());
    }
}
