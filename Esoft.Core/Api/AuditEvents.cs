using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Esoft.Core.Api;

public sealed record AuditEvent(
    string Action,
    string ResourceType,
    string ResourceId,
    string Outcome,
    DateTimeOffset OccurredAtUtc,
    string? ActorId = null,
    string? CorrelationId = null,
    IReadOnlyDictionary<string, object?>? Details = null);

public interface IAuditEventWriter
{
    void Write(AuditEvent auditEvent);
}

public sealed class StructuredAuditEventWriter(
    ILogger<StructuredAuditEventWriter> logger,
    IHttpContextAccessor httpContextAccessor) : IAuditEventWriter
{
    public void Write(AuditEvent auditEvent)
    {
        var context = httpContextAccessor.HttpContext;
        var actorId = auditEvent.ActorId
            ?? context?.User.FindFirstValue("sub")
            ?? context?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? "system";
        var correlationId = auditEvent.CorrelationId
            ?? context?.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString()
            ?? Activity.Current?.TraceId.ToString();

        logger.LogInformation(
            "AUDIT {Action} {ResourceType} {ResourceId} by {ActorId} => {Outcome}; CorrelationId={CorrelationId}; Details={@Details}",
            auditEvent.Action,
            auditEvent.ResourceType,
            auditEvent.ResourceId,
            actorId,
            auditEvent.Outcome,
            correlationId,
            auditEvent.Details);
    }
}
