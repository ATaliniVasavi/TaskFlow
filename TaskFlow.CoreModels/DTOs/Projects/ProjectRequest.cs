using System.ComponentModel.DataAnnotations;
using TaskFlow.CoreModels.Enums;

namespace TaskFlow.CoreModels.Dtos.Projects;

public sealed class ProjectRequest
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; init; }

    public DateOnly? Deadline { get; init; }
    public ProjectStatus Status { get; init; } = ProjectStatus.Active;
    public int? ManagerId { get; init; }
}
