using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Dtos.Projects;
using TaskFlow.CoreModels.Dtos.Shared;
using TaskFlow.CoreModels.Entities;
using TaskFlow.CoreModels.Enums;
using TaskStatus = TaskFlow.CoreModels.Enums.TaskStatus;

namespace TaskFlow.Business.Services;

public sealed class ProjectService(IUnitOfWork unitOfWork, IRealtimeUpdatePublisher? realtime = null) : IProjectService
{
    public async Task<PagedResult<ProjectResponse>> GetProjectsAsync(int userId, IReadOnlyCollection<string> roles, string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = VisibleProjects(userId, roles).Where(x => x.Status != ProjectStatus.Archived).AsNoTracking().Include(x => x.Manager).Include(x => x.Tasks).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search.Trim()) || (x.Description != null && x.Description.Contains(search.Trim())));
        var count = await query.CountAsync(cancellationToken);
        var projects = await query.OrderBy(x => x.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new(projects.Select(Map).ToArray(), page, pageSize, count, (int)Math.Ceiling(count / (double)pageSize));
    }

    public async Task<ProjectResponse?> GetProjectAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var project = await VisibleProjects(userId, roles).AsNoTracking().Include(x => x.Manager).Include(x => x.Tasks).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return project is null ? null : Map(project);
    }

    public async Task<IReadOnlyList<ProjectManagerOption>> GetManagerOptionsAsync(IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(roles)) throw new UnauthorizedAccessException("Only administrators can assign project managers.");
        return await unitOfWork.Users.Query().AsNoTracking()
            .Where(user => user.IsActive && user.UserRoles.Any(userRole => userRole.Role.Name == "Project Manager"))
            .OrderBy(user => user.DisplayName)
            .Select(user => new ProjectManagerOption(user.Id, user.DisplayName, user.Email))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectManagerCandidate>> GetManagerCandidatesAsync(IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(roles)) throw new UnauthorizedAccessException("Only administrators can manage project manager roles.");
        return await unitOfWork.Users.Query().AsNoTracking().Where(user => user.IsActive && user.UserRoles.Any(userRole =>
                userRole.Role.Name == "Member" || userRole.Role.Name == "Project Manager"))
            .OrderBy(user => user.DisplayName)
            .Select(user => new ProjectManagerCandidate(user.Id, user.DisplayName, user.Email,
                user.UserRoles.Any(userRole => userRole.Role.Name == "Project Manager")))
            .ToListAsync(cancellationToken);
    }

    public async Task GrantProjectManagerRoleAsync(int targetUserId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(roles)) throw new UnauthorizedAccessException("Only administrators can grant project manager roles.");
        var user = await unitOfWork.Users.Query().FirstOrDefaultAsync(x => x.Id == targetUserId && x.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException("Active user not found.");
        var assignedRoles = await unitOfWork.UserRoles.Query().Include(userRole => userRole.Role)
            .Where(userRole => userRole.UserId == user.Id).ToListAsync(cancellationToken);
        if (assignedRoles.Any(userRole => userRole.Role.Name == "Administrator"))
            throw new ArgumentException("Administrator accounts cannot be changed to project managers.");
        if (!assignedRoles.Any(userRole => userRole.Role.Name == "Member" || userRole.Role.Name == "Project Manager"))
            throw new ArgumentException("Only an active member account can be promoted to project manager.");
        var role = await unitOfWork.Roles.Query().FirstOrDefaultAsync(x => x.Name == "Project Manager", cancellationToken)
            ?? throw new InvalidOperationException("The Project Manager role is missing.");
        if (!assignedRoles.Any(userRole => userRole.RoleId == role.Id))
        {
            foreach (var assignedRole in assignedRoles) unitOfWork.UserRoles.Remove(assignedRole);
            await unitOfWork.UserRoles.AddAsync(new UserRole { UserId = user.Id, RoleId = role.Id }, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<ProjectResponse> CreateProjectAsync(ProjectRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        RequireManager(roles);
        var managerId = IsAdmin(roles) ? request.ManagerId ?? throw new ArgumentException("Select a project manager for this project.") : userId;
        var manager = await RequireActiveProjectManagerAsync(managerId, cancellationToken);
        var project = new Project { Name = request.Name.Trim(), Description = Clean(request.Description), ManagerId = managerId, Manager = manager, Deadline = request.Deadline, Status = request.Status };
        await unitOfWork.Projects.AddAsync(project, cancellationToken);
        await unitOfWork.ProjectMembers.AddAsync(new ProjectMember { Project = project, User = manager }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(project);
    }

    public async Task<ProjectResponse?> UpdateProjectAsync(int id, ProjectRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var project = await unitOfWork.Projects.Query().Include(x => x.Manager).Include(x => x.Tasks).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (project is null) return null;
        EnsureManager(project, userId, roles);
        if (IsAdmin(roles) && request.ManagerId is { } newManagerId && newManagerId != project.ManagerId)
        {
            var manager = await RequireActiveProjectManagerAsync(newManagerId, cancellationToken);
            project.ManagerId = manager.Id;
            project.Manager = manager;
            if (!await unitOfWork.ProjectMembers.Query().AnyAsync(x => x.ProjectId == project.Id && x.UserId == manager.Id, cancellationToken))
                await unitOfWork.ProjectMembers.AddAsync(new ProjectMember { ProjectId = project.Id, UserId = manager.Id }, cancellationToken);
        }
        project.Name = request.Name.Trim(); project.Description = Clean(request.Description); project.Deadline = request.Deadline; project.Status = request.Status;
        unitOfWork.Projects.Update(project);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(project);
    }

    public async Task<bool> ArchiveProjectAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var project = await unitOfWork.Projects.GetByIdAsync(id, cancellationToken);
        if (project is null) return false;
        EnsureManager(project, userId, roles); project.Status = ProjectStatus.Archived; unitOfWork.Projects.Update(project);
        await unitOfWork.SaveChangesAsync(cancellationToken); return true;
    }

    public async Task<IReadOnlyList<ProjectMemberResponse>> GetMembersAsync(int projectId, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        await RequireVisibleProjectAsync(projectId, userId, roles, cancellationToken);
        return await unitOfWork.ProjectMembers.Query().AsNoTracking().Where(x => x.ProjectId == projectId).Include(x => x.User)
            .OrderBy(x => x.User.DisplayName).Select(x => new ProjectMemberResponse(x.UserId, x.User.DisplayName, x.User.Email, x.JoinedAt,
                x.User.IsActive && x.User.UserRoles.Any(userRole => userRole.Role.Name == "Member"))).ToListAsync(cancellationToken);
    }

    public async Task<ProjectMemberResponse> AddMemberAsync(int projectId, string email, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var project = await unitOfWork.Projects.GetByIdAsync(projectId, cancellationToken) ?? throw new KeyNotFoundException("Project not found.");
        EnsureManager(project, userId, roles);
        var normalized = email.Trim().ToUpperInvariant();
        var user = await unitOfWork.Users.Query().FirstOrDefaultAsync(x => x.NormalizedEmail == normalized && x.IsActive, cancellationToken) ?? throw new KeyNotFoundException("No active account exists for that email.");
        if (!await unitOfWork.UserRoles.Query().AnyAsync(userRole => userRole.UserId == user.Id && (userRole.Role.Name == "Member" || userRole.Role.Name == "Viewer"), cancellationToken))
            throw new ArgumentException("Only member or viewer accounts can be added to a project.");
        var member = await unitOfWork.ProjectMembers.Query().FirstOrDefaultAsync(x => x.ProjectId == projectId && x.UserId == user.Id, cancellationToken);
        if (member is null)
        {
            member = new ProjectMember { ProjectId = projectId, UserId = user.Id };
            await unitOfWork.ProjectMembers.AddAsync(member, cancellationToken); await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return new(user.Id, user.DisplayName, user.Email, member.JoinedAt,
            await unitOfWork.UserRoles.Query().AnyAsync(userRole => userRole.UserId == user.Id && userRole.Role.Name == "Member", cancellationToken));
    }

    public async Task<int?> RemoveMemberAsync(int projectId, int memberId, int? reassignTasksToUserId, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var project = await unitOfWork.Projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return null;
        EnsureManager(project, userId, roles);
        if (memberId == project.ManagerId) throw new ArgumentException("The assigned project manager cannot be removed from the project.");
        var member = await unitOfWork.ProjectMembers.Query().FirstOrDefaultAsync(x => x.ProjectId == projectId && x.UserId == memberId, cancellationToken);
        if (member is null) return null;

        if (reassignTasksToUserId == memberId)
            throw new ArgumentException("Choose a different project member or leave the tasks unassigned.");

        if (reassignTasksToUserId.HasValue)
        {
            var replacementIsMember = await unitOfWork.ProjectMembers.Query().AnyAsync(
                x => x.ProjectId == projectId && x.UserId == reassignTasksToUserId.Value, cancellationToken);
            if (!replacementIsMember)
                throw new ArgumentException("The replacement assignee must already be a member of this project.");
            var replacementIsAssignable = await unitOfWork.UserRoles.Query().AnyAsync(
                x => x.UserId == reassignTasksToUserId.Value && x.User.IsActive && x.Role.Name == "Member", cancellationToken);
            if (!replacementIsAssignable)
                throw new ArgumentException("Tasks can only be assigned to a project member with the Member role.");
        }

        var assignedTasks = await unitOfWork.Tasks.Query()
            .Where(task => task.ProjectId == projectId && task.AssigneeId == memberId)
            .ToListAsync(cancellationToken);
        var notifications = new List<Notification>();
        foreach (var task in assignedTasks)
        {
            await unitOfWork.TaskHistory.AddAsync(new TaskHistory
            {
                TaskId = task.Id,
                ActorId = userId,
                Field = "Assignee",
                OldValue = memberId.ToString(),
                NewValue = reassignTasksToUserId?.ToString()
            }, cancellationToken);
            task.AssigneeId = reassignTasksToUserId;
            task.UpdatedAt = DateTimeOffset.UtcNow;
            unitOfWork.Tasks.Update(task);

            if (reassignTasksToUserId.HasValue)
            {
                var notification = new Notification
                {
                    RecipientId = reassignTasksToUserId.Value,
                    Type = "task.assigned",
                    PayloadJson = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        taskId = task.Id,
                        task.Title,
                        projectName = project.Name
                    })
                };
                notifications.Add(notification);
                await unitOfWork.Notifications.AddAsync(notification, cancellationToken);
            }
        }

        unitOfWork.ProjectMembers.Remove(member);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var task in assignedTasks)
            await (realtime?.TaskChangedAsync(projectId, task.Id, "updated", cancellationToken) ?? Task.CompletedTask);
        foreach (var notification in notifications)
        {
            var response = new TaskFlow.CoreModels.Dtos.Notifications.NotificationResponse(
                notification.Id, notification.Type, notification.PayloadJson, notification.CreatedAt, notification.ReadAt);
            await (realtime?.NotificationCreatedAsync(notification.RecipientId, response, cancellationToken) ?? Task.CompletedTask);
        }
        return assignedTasks.Count;
    }

    private IQueryable<Project> VisibleProjects(int userId, IReadOnlyCollection<string> roles)
    {
        var query = unitOfWork.Projects.Query();
        return roles.Contains("Administrator", StringComparer.OrdinalIgnoreCase) ? query : query.Where(x => x.ManagerId == userId || x.Members.Any(m => m.UserId == userId));
    }
    private async Task RequireVisibleProjectAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken ct) =>
        _ = await VisibleProjects(userId, roles).AnyAsync(x => x.Id == id, ct) ? true : throw new KeyNotFoundException("Project not found.");
    private static void RequireManager(IReadOnlyCollection<string> roles)
    { if (!roles.Contains("Administrator", StringComparer.OrdinalIgnoreCase) && !roles.Contains("Project Manager", StringComparer.OrdinalIgnoreCase)) throw new UnauthorizedAccessException("Only administrators and project managers can manage projects."); }
    private static void EnsureManager(Project project, int userId, IReadOnlyCollection<string> roles)
    { if (!roles.Contains("Administrator", StringComparer.OrdinalIgnoreCase) && !(roles.Contains("Project Manager", StringComparer.OrdinalIgnoreCase) && project.ManagerId == userId)) throw new UnauthorizedAccessException("You cannot manage this project."); }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool IsAdmin(IReadOnlyCollection<string> roles) => roles.Contains("Administrator", StringComparer.OrdinalIgnoreCase);
    private async Task<User> RequireActiveProjectManagerAsync(int managerId, CancellationToken cancellationToken) =>
        await unitOfWork.Users.Query().FirstOrDefaultAsync(user => user.Id == managerId && user.IsActive && user.UserRoles.Any(userRole => userRole.Role.Name == "Project Manager"), cancellationToken)
        ?? throw new ArgumentException("The selected account is not an active project manager.");
    private static ProjectResponse Map(Project project) => new(project.Id, project.Name, project.Description, project.ManagerId, project.Manager?.DisplayName ?? "", project.Deadline,
        project.Status, project.Tasks?.Count ?? 0, project.Tasks?.Count(x => x.Status == TaskStatus.Completed) ?? 0);
}
