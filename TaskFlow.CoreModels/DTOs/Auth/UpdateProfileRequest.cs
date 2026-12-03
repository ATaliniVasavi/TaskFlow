using System.ComponentModel.DataAnnotations;

namespace TaskFlow.CoreModels.Dtos.Auth;

public sealed class UpdateProfileRequest
{
    [Required, StringLength(160, MinimumLength = 2)]
    public string DisplayName { get; init; } = string.Empty;

    public string? CurrentPassword { get; init; }
    public string? NewPassword { get; init; }
}
