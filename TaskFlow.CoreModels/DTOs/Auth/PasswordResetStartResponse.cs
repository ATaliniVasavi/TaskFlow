namespace TaskFlow.CoreModels.Dtos.Auth;

public sealed record PasswordResetStartResponse(string Message, string? DevelopmentOtp);
