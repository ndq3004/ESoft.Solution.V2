using ESoft.Notifications.Application;
using ESoft.Notifications.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Notifications.API.Controllers;

[ApiController]
[Route("api/v1/notifications")]
public sealed class NotificationsController(NotificationService service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Notification>> Send(SendNotification request, CancellationToken cancellationToken)
    {
        var notification = await service.SendAsync(request, cancellationToken);
        return AcceptedAtAction(nameof(Get), new { id = notification.Id }, notification);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Notification>> Get(Guid id, CancellationToken cancellationToken)
    {
        var notification = await service.GetAsync(id, cancellationToken);
        return notification is null ? NotFound() : Ok(notification);
    }
}
