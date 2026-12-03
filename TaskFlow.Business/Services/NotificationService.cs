using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Dtos.Notifications;

namespace TaskFlow.Business.Services;

public sealed class NotificationService(IUnitOfWork unitOfWork) : INotificationService
{
    public async Task<IReadOnlyList<NotificationResponse>> GetMyNotificationsAsync(int userId, CancellationToken cancellationToken = default) =>
        await unitOfWork.Notifications.Query().AsNoTracking().Where(x => x.RecipientId == userId).OrderByDescending(x => x.CreatedAt).Take(50)
            .Select(x => new NotificationResponse(x.Id, x.Type, x.PayloadJson, x.CreatedAt, x.ReadAt)).ToListAsync(cancellationToken);
    public async Task<bool> MarkReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default)
    {
        var item = await unitOfWork.Notifications.Query().FirstOrDefaultAsync(x => x.Id == notificationId && x.RecipientId == userId, cancellationToken);
        if (item is null) return false;
        item.ReadAt ??= DateTimeOffset.UtcNow; unitOfWork.Notifications.Update(item); await unitOfWork.SaveChangesAsync(cancellationToken); return true;
    }
    public async Task MarkAllReadAsync(int userId, CancellationToken cancellationToken = default)
    {
        var unread = await unitOfWork.Notifications.Query().Where(x => x.RecipientId == userId && x.ReadAt == null).ToListAsync(cancellationToken);
        foreach (var item in unread) item.ReadAt = DateTimeOffset.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
