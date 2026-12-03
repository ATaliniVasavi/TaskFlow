using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces;

namespace TaskFlow.API.Hubs;

/// <summary>
/// Authenticated users are added only to projects they manage or belong to.
/// </summary>
 [Authorize]
public sealed class NotificationsHub(IUnitOfWork unitOfWork) : Hub
{
    public static string ProjectGroup(int projectId) => $"project:{projectId}";

    public override async Task OnConnectedAsync()
    {
        var userIdText = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(userIdText, out var userId))
        {
            var projectIds = await unitOfWork.Projects.Query().AsNoTracking()
                .Where(project => project.ManagerId == userId || project.Members.Any(member => member.UserId == userId))
                .Select(project => project.Id).ToListAsync(Context.ConnectionAborted);
            foreach (var projectId in projectIds)
                await Groups.AddToGroupAsync(Context.ConnectionId, ProjectGroup(projectId), Context.ConnectionAborted);
        }
        await base.OnConnectedAsync();
    }
}
