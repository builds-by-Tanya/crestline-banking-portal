using System.Security.Claims;
using Crestline.Core.DTOs.Notifications;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crestline.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public sealed class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<NotificationListResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationListResponse>> GetNotifications(
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var result = await notificationService.GetUserNotificationsAsync(userId, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType<NotificationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationDto>> MarkRead(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var updated = await notificationService.MarkAsReadAsync(id, userId, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        await notificationService.MarkAllAsReadAsync(userId, cancellationToken);
        return NoContent();
    }

    private Guid GetAuthenticatedUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var userId))
            throw new UnauthorizedException("Invalid authentication token.");
        return userId;
    }
}
