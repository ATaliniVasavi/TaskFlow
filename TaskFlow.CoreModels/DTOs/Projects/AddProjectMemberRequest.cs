using System.ComponentModel.DataAnnotations;

namespace TaskFlow.CoreModels.Dtos.Projects;

public sealed class AddProjectMemberRequest
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;
}
