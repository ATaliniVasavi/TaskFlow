using TaskFlow.CoreModels.Dtos.Projects;
using TaskFlow.CoreModels.Dtos.Shared;

namespace TaskFlow.Application.Interfaces;

public interface IProjectService
{
    Task<PagedResult<ProjectResponse>> GetProjectsAsync(int userId, IReadOnlyCollection<string> roles, string? search, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<ProjectResponse?> GetProjectAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectManagerOption>> GetManagerOptionsAsync(IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectManagerCandidate>> GetManagerCandidatesAsync(IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task GrantProjectManagerRoleAsync(int targetUserId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<ProjectResponse> CreateProjectAsync(ProjectRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<ProjectResponse?> UpdateProjectAsync(int id, ProjectRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<bool> ArchiveProjectAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectMemberResponse>> GetMembersAsync(int projectId, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<ProjectMemberResponse> AddMemberAsync(int projectId, string email, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<int?> RemoveMemberAsync(int projectId, int memberId, int? reassignTasksToUserId, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
}
