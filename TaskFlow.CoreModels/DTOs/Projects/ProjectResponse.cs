using TaskFlow.CoreModels.Enums;

namespace TaskFlow.CoreModels.Dtos.Projects;

public sealed record ProjectResponse(
    int Id,
    string Name,
    string? Description,
    int ManagerId,
    string ManagerName,
    DateOnly? Deadline,
    ProjectStatus Status,
    int TaskCount,
    int CompletedTaskCount);
