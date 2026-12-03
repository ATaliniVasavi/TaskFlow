using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels;
using TaskFlow.CoreModels.Dtos.Notifications;

namespace TaskFlow.API.Controllers;

[ApiController, Authorize, Route("api/v1/notifications")]
public sealed class NotificationsController(INotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<GenericResponse<IReadOnlyList<NotificationResponse>>> List(CancellationToken ct)
    {
        var result = await notifications.GetMyNotificationsAsync(UserId, ct);
        return new GenericResponse<IReadOnlyList<NotificationResponse>> { Status = true, Data = result, Message = "Notifications loaded." };
    }

    [HttpPatch("{id:int}/read")]
    public async Task<GenericResponse<bool>> MarkRead(int id, CancellationToken ct)
    {
        var updated = await notifications.MarkReadAsync(id, UserId, ct);
        if (!updated) throw new KeyNotFoundException("Notification was not found.");
        return new GenericResponse<bool> { Status = true, Data = true, Message = "Notification marked as read." };
    }

    [HttpPatch("read-all")]
    public async Task<GenericResponse<bool>> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(UserId, ct);
        return new GenericResponse<bool> { Status = true, Data = true, Message = "Notifications marked as read." };
    }

    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException("A valid user identity is required.");
}
