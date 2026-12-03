using System.ComponentModel.DataAnnotations;

namespace TaskFlow.CoreModels.Dtos.Auth;

public sealed class ResetPasswordRequest
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(6, MinimumLength = 6)]
    public string Otp { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    public string NewPassword { get; init; } = string.Empty;
}
