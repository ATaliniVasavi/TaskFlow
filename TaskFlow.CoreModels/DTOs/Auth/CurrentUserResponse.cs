namespace TaskFlow.CoreModels.Dtos.Auth;

public sealed record CurrentUserResponse(int UserId, string? DisplayName, string? Email, IReadOnlyList<string> Roles);
