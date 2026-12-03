using System.ComponentModel.DataAnnotations;

namespace TaskFlow.CoreModels.Dtos.Auth;

public sealed class VerifyPasswordResetOtpRequest
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(6, MinimumLength = 6)]
    public string Otp { get; init; } = string.Empty;
}
