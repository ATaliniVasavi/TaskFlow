using Microsoft.AspNetCore.SignalR;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Dtos.Notifications;

namespace TaskFlow.API.Hubs;

public sealed class SignalRNotificationPublisher(IHubContext<NotificationsHub> hub, ILogger<SignalRNotificationPublisher> logger) : IRealtimeUpdatePublisher
{
    public Task TaskChangedAsync(int projectId, int taskId, string action, CancellationToken cancellationToken = default) =>
        SendSafelyAsync(hub.Clients.Group(NotificationsHub.ProjectGroup(projectId)), "TaskChanged", new { projectId, taskId, action }, cancellationToken);

    public Task NotificationCreatedAsync(int recipientId, NotificationResponse notification, CancellationToken cancellationToken = default) =>
        SendSafelyAsync(hub.Clients.User(recipientId.ToString()), "NotificationReceived", notification, cancellationToken);

    private async Task SendSafelyAsync(IClientProxy clients, string eventName, object payload, CancellationToken cancellationToken)
    {
        try { await clients.SendAsync(eventName, payload, cancellationToken); }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not deliver live event {EventName}; saved data remains available through the API.", eventName);
        }
    }
}
