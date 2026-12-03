using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Application.Features.Notifications;
using ProjectPlanner.Contracts.Reporting;
using ProjectPlanner.Domain.Entities;

namespace ProjectPlanner.Infrastructure.Notifications;

/// <summary>Notifikasi user. Hanya pemilik; mark read &amp; read-all. Tidak membuat notifikasi (Fase lain).</summary>
public sealed class NotificationService : INotificationService
{
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public NotificationService(IApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<NotificationResponse>> ListAsync(Guid userId, bool unreadOnly, CancellationToken cancellationToken)
    {
        var query = _context.Notifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId);

        if (unreadOnly)
        {
            query = query.Where(notification => notification.ReadAt == null);
        }

        var notifications = await query
            .OrderByDescending(notification => notification.CreatedAt)
            .ToListAsync(cancellationToken);

        return notifications.Select(ToResponse).ToList();
    }

    public async Task<NotificationResponse> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(candidate => candidate.Id == notificationId && candidate.UserId == userId, cancellationToken);

        if (notification is null)
        {
            throw new NotificationException("notification.not_found", "Notifikasi tidak ditemukan.", 404);
        }

        if (notification.ReadAt is null)
        {
            notification.ReadAt = _timeProvider.GetUtcNow();
            await _context.SaveChangesAsync(cancellationToken);
        }

        return ToResponse(notification);
    }

    public async Task<int> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        var unread = await _context.Notifications
            .Where(notification => notification.UserId == userId && notification.ReadAt == null)
            .ToListAsync(cancellationToken);

        var now = _timeProvider.GetUtcNow();
        foreach (var notification in unread)
        {
            notification.ReadAt = now;
        }

        if (unread.Count > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return unread.Count;
    }

    private static NotificationResponse ToResponse(Notification notification)
    {
        return new NotificationResponse
        {
            Id = notification.Id,
            UserId = notification.UserId,
            ProjectId = notification.ProjectId,
            TaskId = notification.TaskId,
            Type = notification.Type,
            Title = notification.Title,
            Message = notification.Message,
            TargetUrl = notification.TargetUrl,
            CreatedAt = notification.CreatedAt,
            ReadAt = notification.ReadAt,
        };
    }
}
