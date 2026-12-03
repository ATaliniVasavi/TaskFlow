using TaskFlow.CoreModels.Dtos.Notifications;

namespace TaskFlow.Application.Interfaces;

/// <summary>Lets the business layer publish saved changes without depending on SignalR.</summary>
public interface IRealtimeUpdatePublisher
{
    Task TaskChangedAsync(int projectId, int taskId, string action, CancellationToken cancellationToken = default);
    Task NotificationCreatedAsync(int recipientId, NotificationResponse notification, CancellationToken cancellationToken = default);
}
