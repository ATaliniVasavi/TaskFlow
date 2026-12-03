namespace TaskFlow.CoreModels.Dtos.Auth;

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    int UserId,
    string DisplayName,
    string Email,
    IReadOnlyList<string> Roles);
