using System.ComponentModel.DataAnnotations;
using TaskFlow.CoreModels.Enums;
using TaskStatus = TaskFlow.CoreModels.Enums.TaskStatus;

namespace TaskFlow.CoreModels.Dtos.Tasks;

public sealed record TaskResponse(
    int Id,
    int ProjectId,
    string ProjectName,
    string Title,
    string? Description,
    int? AssigneeId,
    string? AssigneeName,
    int? CreatedById,
    TaskStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate,
    decimal? EstimatedHours,
    decimal? ActualHours,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);

public sealed class CreateTaskRequest
{
    public CreateTaskRequest() { }

    public CreateTaskRequest(string title, string? description, int projectId, int? assigneeId,
        TaskPriority priority = TaskPriority.Medium, DateOnly? dueDate = null, decimal? estimatedHours = null)
    {
        Title = title;
        Description = description;
        ProjectId = projectId;
        AssigneeId = assigneeId;
        Priority = priority;
        DueDate = dueDate;
        EstimatedHours = estimatedHours;
    }

    [Required, StringLength(200, MinimumLength = 1)]
    public string Title { get; init; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; init; }

    [Required]
    public int ProjectId { get; init; }

    public int? AssigneeId { get; init; }
    public TaskStatus Status { get; init; } = TaskStatus.Todo;
    public TaskPriority Priority { get; init; } = TaskPriority.Medium;
    public DateOnly? DueDate { get; init; }
    public decimal? EstimatedHours { get; init; }
}

public sealed class UpdateTaskRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Title { get; init; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; init; }

    [Required]
    public int ProjectId { get; init; }

    public int? AssigneeId { get; init; }
    public TaskStatus Status { get; init; }
    public TaskPriority Priority { get; init; } = TaskPriority.Medium;
    public DateOnly? DueDate { get; init; }
    public decimal? EstimatedHours { get; init; }
}

public sealed record UpdateTaskStatusRequest(TaskStatus Status);
