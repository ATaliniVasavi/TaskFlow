namespace TaskFlow.CoreModels.Dtos.Projects;

public sealed record ProjectMemberResponse(int UserId, string DisplayName, string Email, DateTimeOffset JoinedAt, bool CanBeAssigned);
