namespace TaskFlow.CoreModels.Dtos.Notifications;

public sealed record NotificationResponse(int Id, string Type, string PayloadJson, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
