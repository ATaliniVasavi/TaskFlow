namespace TaskFlow.CoreModels.Dtos.Auth;

/// <summary>The refresh token is sent as an HttpOnly cookie; only the access response goes in JSON.</summary>
public sealed record AuthTokenResult(AuthResponse Response, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);
