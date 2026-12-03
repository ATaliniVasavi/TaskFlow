namespace TaskFlow.CoreModels.Dtos.Projects;

/// <summary>Reassigns all of the member's project tasks to another member, or leaves them unassigned.</summary>
public sealed record RemoveProjectMemberRequest(int? ReassignTasksToUserId);
