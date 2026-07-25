using ESoft.Notifications.API.Contracts.V1;
using ESoft.Notifications.Application;
using ESoft.Notifications.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;

namespace ESoft.Notifications.API.Controllers;

[ApiController]
[Route("api/v1/notifications")]
public sealed class NotificationsController(NotificationService service) : ControllerBase
{
    [Authorize(Policy = EsoftPolicies.NotificationsManage)]
    [HttpPost]
    public async Task<ActionResult<NotificationResponse>> Send(
        SendNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var channel = ParseChannel(request.Channel);
        var notification = await service.SendAsync(
            new SendNotification(request.Recipient, request.Subject, request.Body, channel),
            cancellationToken);
        return AcceptedAtAction(nameof(Get), new { id = notification.Id }, ToResponse(notification));
    }

    [Authorize(Policy = EsoftPolicies.NotificationsRead)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<NotificationResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var notification = await service.GetAsync(id, cancellationToken);
        return notification is null ? NotFound() : Ok(ToResponse(notification));
    }

    private static NotificationChannel ParseChannel(string channel) =>
        Enum.TryParse<NotificationChannel>(channel, true, out var value)
            ? value
            : throw new ArgumentException($"Unsupported notification channel '{channel}'.", nameof(channel));

    private static NotificationResponse ToResponse(Notification notification) =>
        new(
            notification.Id,
            notification.Recipient,
            notification.Subject,
            notification.Channel.ToString(),
            notification.Status.ToString(),
            notification.CreatedAt,
            notification.SentAt,
            notification.FailureReason);
}
