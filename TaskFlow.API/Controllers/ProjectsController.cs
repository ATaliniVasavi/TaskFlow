using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels;
using TaskFlow.CoreModels.Dtos.Projects;
using TaskFlow.CoreModels.Dtos.Shared;

namespace TaskFlow.API.Controllers;

[ApiController, Authorize, Route("api/v1/[controller]")]
public sealed class ProjectsController(IProjectService projects) : ControllerBase
{
    [HttpGet]
    public async Task<GenericResponse<PagedResult<ProjectResponse>>> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var result = await projects.GetProjectsAsync(UserId, Roles, search, page, pageSize, ct);
        return new GenericResponse<PagedResult<ProjectResponse>> { Status = true, Data = result, Message = "Projects loaded." };
    }

    [HttpGet("managers")]
    public async Task<GenericResponse<IReadOnlyList<ProjectManagerOption>>> Managers(CancellationToken ct)
    {
        var result = await projects.GetManagerOptionsAsync(Roles, ct);
        return new GenericResponse<IReadOnlyList<ProjectManagerOption>> { Status = true, Data = result, Message = "Managers loaded." };
    }

    [HttpGet("manager-candidates")]
    public async Task<GenericResponse<IReadOnlyList<ProjectManagerCandidate>>> ManagerCandidates(CancellationToken ct)
    {
        var result = await projects.GetManagerCandidatesAsync(Roles, ct);
        return new GenericResponse<IReadOnlyList<ProjectManagerCandidate>> { Status = true, Data = result, Message = "Manager candidates loaded." };
    }

    [HttpPost("managers/{managerId:int}/grant-role")]
    public async Task<GenericResponse<bool>> GrantManagerRole(int managerId, CancellationToken ct)
    {
        await projects.GrantProjectManagerRoleAsync(managerId, Roles, ct);
        return new GenericResponse<bool> { Status = true, Data = true, Message = "Project manager role assigned." };
    }

    [HttpGet("{id:int}")]
    public async Task<GenericResponse<ProjectResponse>> Get(int id, CancellationToken ct)
    {
        var project = await projects.GetProjectAsync(id, UserId, Roles, ct)
            ?? throw new KeyNotFoundException("Project was not found.");
        return new GenericResponse<ProjectResponse> { Status = true, Data = project, Message = "Project loaded." };
    }

    [HttpPost]
    public async Task<GenericResponse<ProjectResponse>> Create(ProjectRequest request, CancellationToken ct)
    {
        var project = await projects.CreateProjectAsync(request, UserId, Roles, ct);
        return new GenericResponse<ProjectResponse> { Status = true, Data = project, Message = "Project created." };
    }

    [HttpPut("{id:int}")]
    public async Task<GenericResponse<ProjectResponse>> Update(int id, ProjectRequest request, CancellationToken ct)
    {
        var project = await projects.UpdateProjectAsync(id, request, UserId, Roles, ct)
            ?? throw new KeyNotFoundException("Project was not found.");
        return new GenericResponse<ProjectResponse> { Status = true, Data = project, Message = "Project updated." };
    }

    [HttpDelete("{id:int}")]
    public async Task<GenericResponse<bool>> Archive(int id, CancellationToken ct)
    {
        var archived = await projects.ArchiveProjectAsync(id, UserId, Roles, ct);
        if (!archived) throw new KeyNotFoundException("Project was not found.");
        return new GenericResponse<bool> { Status = true, Data = true, Message = "Project archived." };
    }

    [HttpGet("{id:int}/members")]
    public async Task<GenericResponse<IReadOnlyList<ProjectMemberResponse>>> Members(int id, CancellationToken ct)
    {
        var result = await projects.GetMembersAsync(id, UserId, Roles, ct);
        return new GenericResponse<IReadOnlyList<ProjectMemberResponse>> { Status = true, Data = result, Message = "Project members loaded." };
    }

    [HttpPost("{id:int}/members")]
    public async Task<GenericResponse<ProjectMemberResponse>> AddMember(int id, AddProjectMemberRequest request, CancellationToken ct)
    {
        var result = await projects.AddMemberAsync(id, request.Email, UserId, Roles, ct);
        return new GenericResponse<ProjectMemberResponse> { Status = true, Data = result, Message = "Member added to project." };
    }

    [HttpPost("{id:int}/members/{memberId:int}/remove")]
    public async Task<GenericResponse<RemoveProjectMemberResponse>> RemoveMember(int id, int memberId, RemoveProjectMemberRequest request, CancellationToken ct)
    {
        var reassignedCount = await projects.RemoveMemberAsync(id, memberId, request.ReassignTasksToUserId, UserId, Roles, ct);
        if (!reassignedCount.HasValue) throw new KeyNotFoundException("Project member was not found.");
        return new GenericResponse<RemoveProjectMemberResponse>
        {
            Status = true,
            Data = new RemoveProjectMemberResponse(reassignedCount.Value),
            Message = "Member removed from project."
        };
    }

    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException("A valid user identity is required.");
    private IReadOnlyCollection<string> Roles => User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray();
}
