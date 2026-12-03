using TaskFlow.CoreModels.Dtos.Notifications;

namespace TaskFlow.Application.Interfaces;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationResponse>> GetMyNotificationsAsync(int userId, CancellationToken cancellationToken = default);
    Task<bool> MarkReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(int userId, CancellationToken cancellationToken = default);
}
