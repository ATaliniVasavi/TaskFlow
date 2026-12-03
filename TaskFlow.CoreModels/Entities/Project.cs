using TaskFlow.CoreModels.Enums;

namespace TaskFlow.CoreModels.Entities;

public sealed class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int ManagerId { get; set; }
    public User Manager { get; set; } = null!;
    public DateOnly? Deadline { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Planning;
    public ICollection<ProjectMember> Members { get; set; } = [];
    public ICollection<TaskItem> Tasks { get; set; } = [];
}
