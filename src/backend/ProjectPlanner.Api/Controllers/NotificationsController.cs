using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Features.Notifications;

namespace ProjectPlanner.Api.Controllers;

/// <summary>Notifications `GET`, `PATCH {id}/read`, `POST /read-all`. Hanya pemilik. `unreadOnly`.</summary>
[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        var notifications = await _notificationService.ListAsync(GetUserId(), unreadOnly, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("notification.list", "Notifikasi berhasil diambil", notifications));
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        var notification = await _notificationService.MarkReadAsync(GetUserId(), id, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("notification.read", "Notifikasi ditandai dibaca", notification));
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        var count = await _notificationService.MarkAllReadAsync(GetUserId(), cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("notification.read_all", "Semua notifikasi ditandai dibaca", new { count }));
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

        return Guid.Parse(value ?? Guid.Empty.ToString());
    }
}
