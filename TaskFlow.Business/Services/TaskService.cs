using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Dtos.Shared;
using TaskFlow.CoreModels.Dtos.Notifications;
using TaskFlow.CoreModels.Dtos.Tasks;
using TaskFlow.CoreModels.Entities;
using TaskFlow.CoreModels.Enums;
using TaskStatus = TaskFlow.CoreModels.Enums.TaskStatus;

namespace TaskFlow.Business.Services;

public sealed class TaskService(IUnitOfWork unitOfWork, IRealtimeUpdatePublisher? realtime = null) : ITaskService
{
    private const int MaxPageSize = 100;

    public async Task<PagedResult<TaskResponse>> GetTasksAsync(int userId, IReadOnlyCollection<string> roles, int? projectId, int? assigneeId,
        TaskStatus? status, TaskPriority? priority, string? search, string? sort, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        IQueryable<TaskItem> query = unitOfWork.Tasks.Query().AsNoTracking().Include(x => x.Project).Include(x => x.Assignee);
        if (!IsAdmin(roles)) query = query.Where(x => x.Project.ManagerId == userId || x.Project.Members.Any(member => member.UserId == userId));
        if (projectId.HasValue) query = query.Where(x => x.ProjectId == projectId.Value);
        if (assigneeId.HasValue) query = query.Where(x => x.AssigneeId == assigneeId.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        if (priority.HasValue) query = query.Where(x => x.Priority == priority.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Title.Contains(term) || (x.Description != null && x.Description.Contains(term)) || x.Project.Name.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        query = sort?.ToLowerInvariant() switch
        {
            "duedatedesc" => query.OrderByDescending(x => x.DueDate).ThenBy(x => x.Title),
            "title" => query.OrderBy(x => x.Title),
            "priority" => query.OrderByDescending(x => x.Priority).ThenBy(x => x.DueDate),
            "newest" => query.OrderByDescending(x => x.CreatedAt),
            _ => query.OrderBy(x => x.DueDate).ThenBy(x => x.Title)
        };
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new(items.Select(ToResponse).ToArray(), page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<TaskResponse?> GetTaskAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        IQueryable<TaskItem> query = unitOfWork.Tasks.Query().AsNoTracking().Include(x => x.Project).Include(x => x.Assignee);
        if (!IsAdmin(roles)) query = query.Where(x => x.Project.ManagerId == userId || x.Project.Members.Any(member => member.UserId == userId));
        var task = await query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return task is null ? null : ToResponse(task);
    }

    // Retained for existing service-level callers; HTTP requests use the authenticated overload below.
    public async Task<TaskResponse> CreateTaskAsync(CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request.Title, request.EstimatedHours);
        var project = await unitOfWork.Projects.GetByIdAsync(request.ProjectId, cancellationToken) ?? throw new KeyNotFoundException("Project was not found.");
        return await CreateCoreAsync(request, project.ManagerId, ["Project Manager"], cancellationToken, project);
    }

    public Task<TaskResponse> CreateTaskAsync(CreateTaskRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default) =>
        CreateCoreAsync(request, userId, roles, cancellationToken);

    private async Task<TaskResponse> CreateCoreAsync(CreateTaskRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken, Project? knownProject = null)
    {
        Validate(request.Title, request.EstimatedHours);
        var project = knownProject ?? await unitOfWork.Projects.Query().Include(x => x.Members).FirstOrDefaultAsync(x => x.Id == request.ProjectId, cancellationToken)
            ?? throw new KeyNotFoundException("Project was not found.");
        var canManageProject = IsAdmin(roles) || HasRole(roles, "Project Manager") && project.ManagerId == userId;
        EnsureCanManage(project, userId, roles, allowMemberCreate: true);
        if (!canManageProject && (request.AssigneeId.HasValue || request.Status != TaskStatus.Todo))
            throw new UnauthorizedAccessException("Members can create unassigned tasks in the To do status. A project manager can assign and set task status.");
        if (request.AssigneeId is { } assigneeId)
        {
            var isMember = await unitOfWork.ProjectMembers.Query().AnyAsync(x => x.ProjectId == project.Id && x.UserId == assigneeId, cancellationToken);
            if (!isMember) throw new ArgumentException("The assignee must be a member of this project.");
            if (!await IsAssignableMemberAsync(assigneeId, cancellationToken)) throw new ArgumentException("Tasks can only be assigned to users with the Member role.");
        }
        var task = new TaskItem { ProjectId = project.Id, CreatedById = userId, Title = request.Title.Trim(), Description = Clean(request.Description), AssigneeId = request.AssigneeId,
            Status = request.Status, Priority = request.Priority, DueDate = request.DueDate, EstimatedHours = request.EstimatedHours };
        await unitOfWork.Tasks.AddAsync(task, cancellationToken);
        Notification? assignmentNotification = null;
        if (task.AssigneeId is { } recipient && recipient != userId)
        {
            assignmentNotification = new Notification { RecipientId = recipient, Type = "task.assigned", PayloadJson = JsonSerializer.Serialize(new { taskId = task.Id, task.Title, projectName = project.Name }) };
            await unitOfWork.Notifications.AddAsync(assignmentNotification, cancellationToken);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (assignmentNotification is not null)
            await PublishNotificationAsync(assignmentNotification, cancellationToken);
        await PublishTaskChangedAsync(project.Id, task.Id, "created", cancellationToken);
        return new(task.Id, project.Id, project.Name, task.Title, task.Description, task.AssigneeId, null, task.CreatedById, task.Status, task.Priority, task.DueDate, task.EstimatedHours, task.ActualHours, task.CreatedAt, task.CompletedAt);
    }

    public async Task<TaskResponse?> UpdateTaskAsync(int id, UpdateTaskRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        Validate(request.Title, request.EstimatedHours);
        var task = await unitOfWork.Tasks.Query().Include(x => x.Project).Include(x => x.Assignee).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (task is null) return null;
        EnsureCanManage(task.Project, userId, roles, allowMemberCreate: false);
        var previousProjectId = task.ProjectId;
        var oldStatus = task.Status.ToString();
        var previousAssigneeId = task.AssigneeId;
        if (request.AssigneeId is { } assigneeId)
        {
            if (!await unitOfWork.ProjectMembers.Query().AnyAsync(x => x.ProjectId == request.ProjectId && x.UserId == assigneeId, cancellationToken))
                throw new ArgumentException("The assignee must be a member of this project.");
            if (!await IsAssignableMemberAsync(assigneeId, cancellationToken)) throw new ArgumentException("Tasks can only be assigned to users with the Member role.");
        }
        var destination = await unitOfWork.Projects.Query().FirstOrDefaultAsync(x => x.Id == request.ProjectId, cancellationToken) ?? throw new KeyNotFoundException("Project was not found.");
        EnsureCanManage(destination, userId, roles, allowMemberCreate: false);
        task.ProjectId = destination.Id; task.Project = destination; task.Title = request.Title.Trim(); task.Description = Clean(request.Description);
        task.AssigneeId = request.AssigneeId; task.Status = request.Status; task.Priority = request.Priority; task.DueDate = request.DueDate; task.EstimatedHours = request.EstimatedHours;
        task.UpdatedAt = DateTimeOffset.UtcNow; task.CompletedAt = request.Status == TaskStatus.Completed ? task.CompletedAt ?? DateTimeOffset.UtcNow : null;
        await unitOfWork.TaskHistory.AddAsync(new TaskHistory { TaskId = id, ActorId = userId, Field = "Status", OldValue = oldStatus, NewValue = task.Status.ToString() }, cancellationToken);
        Notification? assignmentNotification = null;
        if (task.AssigneeId is { } newAssignee && newAssignee != userId && newAssignee != previousAssigneeId)
        {
            assignmentNotification = new Notification { RecipientId = newAssignee, Type = "task.assigned", PayloadJson = JsonSerializer.Serialize(new { taskId = task.Id, task.Title, projectName = destination.Name }) };
            await unitOfWork.Notifications.AddAsync(assignmentNotification, cancellationToken);
        }
        unitOfWork.Tasks.Update(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (assignmentNotification is not null)
            await PublishNotificationAsync(assignmentNotification, cancellationToken);
        await PublishTaskChangedAsync(previousProjectId, task.Id, "updated", cancellationToken);
        if (destination.Id != previousProjectId)
            await PublishTaskChangedAsync(destination.Id, task.Id, "created", cancellationToken);
        return ToResponse(task);
    }

    public async Task<TaskResponse?> UpdateStatusAsync(int id, UpdateTaskStatusRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var task = await unitOfWork.Tasks.Query().Include(x => x.Project).ThenInclude(x => x.Manager).Include(x => x.Assignee)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (task is null) return null;
        var canManage = IsAdmin(roles) || (HasRole(roles, "Project Manager") && task.Project.ManagerId == userId);
        if (!canManage && !(HasRole(roles, "Member") && task.AssigneeId == userId)) throw new UnauthorizedAccessException("You cannot update this task.");
        var previous = task.Status;
        task.Status = request.Status; task.UpdatedAt = DateTimeOffset.UtcNow;
        task.CompletedAt = request.Status == TaskStatus.Completed ? task.CompletedAt ?? DateTimeOffset.UtcNow : null;
        await unitOfWork.TaskHistory.AddAsync(new TaskHistory { TaskId = id, ActorId = userId, Field = "Status", OldValue = previous.ToString(), NewValue = task.Status.ToString() }, cancellationToken);
        Notification? statusNotification = null;
        if (previous != request.Status && task.Project.ManagerId != userId)
        {
            statusNotification = new Notification { RecipientId = task.Project.ManagerId, Type = "task.status-changed", PayloadJson = JsonSerializer.Serialize(new { taskId = task.Id, task.Title, status = task.Status.ToString() }) };
            await unitOfWork.Notifications.AddAsync(statusNotification, cancellationToken);
        }
        unitOfWork.Tasks.Update(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (statusNotification is not null)
            await PublishNotificationAsync(statusNotification, cancellationToken);
        await PublishTaskChangedAsync(task.ProjectId, task.Id, "updated", cancellationToken);
        return ToResponse(task);
    }

    public async Task<bool> DeleteTaskAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var task = await unitOfWork.Tasks.Query().Include(x => x.Project).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (task is null) return false;
        if (IsAdmin(roles) || HasRole(roles, "Project Manager") && task.Project.ManagerId == userId) { }
        else if (HasRole(roles, "Member") && task.CreatedById == userId) { }
        else throw new UnauthorizedAccessException("Members can delete only tasks they created. A project manager or administrator can delete any task in the project.");
        var projectId = task.ProjectId;
        unitOfWork.Tasks.Remove(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await PublishTaskChangedAsync(projectId, task.Id, "deleted", cancellationToken);
        return true;
    }

    private static void Validate(string title, decimal? hours)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("A task title is required.");
        if (hours is < 0) throw new ArgumentException("Estimated hours cannot be negative.");
    }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool IsAdmin(IReadOnlyCollection<string> roles) => HasRole(roles, "Administrator");
    private Task<bool> IsAssignableMemberAsync(int userId, CancellationToken cancellationToken) =>
        unitOfWork.UserRoles.Query().AnyAsync(userRole => userRole.UserId == userId && userRole.Role.Name == "Member", cancellationToken);
    private static bool HasRole(IReadOnlyCollection<string> roles, string role) => roles.Contains(role, StringComparer.OrdinalIgnoreCase);
    private static void EnsureCanManage(Project project, int userId, IReadOnlyCollection<string> roles, bool allowMemberCreate)
    {
        if (IsAdmin(roles) || HasRole(roles, "Project Manager") && project.ManagerId == userId) return;
        if (allowMemberCreate && HasRole(roles, "Member") && project.Members.Any(x => x.UserId == userId)) return;
        throw new UnauthorizedAccessException("You do not have permission to change this project task.");
    }
    private static TaskResponse ToResponse(TaskItem task) => new(task.Id, task.ProjectId, task.Project?.Name ?? "", task.Title, task.Description,
        task.AssigneeId, task.Assignee?.DisplayName, task.CreatedById, task.Status, task.Priority, task.DueDate, task.EstimatedHours, task.ActualHours, task.CreatedAt, task.CompletedAt);
    private static NotificationResponse ToNotificationResponse(Notification notification) => new(notification.Id, notification.Type, notification.PayloadJson, notification.CreatedAt, notification.ReadAt);
    private Task PublishNotificationAsync(Notification notification, CancellationToken cancellationToken) =>
        realtime?.NotificationCreatedAsync(notification.RecipientId, ToNotificationResponse(notification), cancellationToken) ?? Task.CompletedTask;
    private Task PublishTaskChangedAsync(int projectId, int taskId, string action, CancellationToken cancellationToken) =>
        realtime?.TaskChangedAsync(projectId, taskId, action, cancellationToken) ?? Task.CompletedTask;
}
