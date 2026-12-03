using System.ComponentModel.DataAnnotations;

namespace TaskFlow.CoreModels.Dtos.Auth;

public sealed class ForgotPasswordRequest
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;
}
