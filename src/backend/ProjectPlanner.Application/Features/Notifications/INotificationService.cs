using ProjectPlanner.Contracts.Reporting;

namespace ProjectPlanner.Application.Features.Notifications;

/// <summary>Notifikasi user. Hanya pemilik; read/unread. `PATCH` read &amp; `read-all`.</summary>
public interface INotificationService
{
    Task<IReadOnlyList<NotificationResponse>> ListAsync(Guid userId, bool unreadOnly, CancellationToken cancellationToken);

    Task<NotificationResponse> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken);

    Task<int> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>Error domain notifikasi.</summary>
public sealed class NotificationException : Exception
{
    public NotificationException(string errorCode, string message, int statusCode = 404)
        : base(message)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }

    public string ErrorCode { get; }

    public int StatusCode { get; }
}
