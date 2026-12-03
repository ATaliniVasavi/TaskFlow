using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels;
using TaskFlow.CoreModels.Dtos.Shared;
using TaskFlow.CoreModels.Dtos.Tasks;
using TaskFlow.CoreModels.Enums;
using TaskStatus = TaskFlow.CoreModels.Enums.TaskStatus;

namespace TaskFlow.API.Controllers;

[ApiController, Authorize, Route("api/v1/[controller]")]
public sealed class TasksController(ITaskService taskService) : ControllerBase
{
    [HttpGet]
    public async Task<GenericResponse<PagedResult<TaskResponse>>> GetTasks([FromQuery] int? projectId, [FromQuery] int? assigneeId, [FromQuery] TaskStatus? status,
        [FromQuery] TaskPriority? priority, [FromQuery] string? search, [FromQuery] string? sort, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var tasks = await taskService.GetTasksAsync(CurrentUserId, CurrentRoles, projectId, assigneeId, status, priority, search, sort, page, pageSize, cancellationToken);
        return new GenericResponse<PagedResult<TaskResponse>> { Status = true, Data = tasks, Message = "Tasks loaded." };
    }

    [HttpGet("{id:int}")]
    public async Task<GenericResponse<TaskResponse>> GetTask(int id, CancellationToken cancellationToken)
    {
        var task = await taskService.GetTaskAsync(id, CurrentUserId, CurrentRoles, cancellationToken)
            ?? throw new KeyNotFoundException("Task was not found.");
        return new GenericResponse<TaskResponse> { Status = true, Data = task, Message = "Task loaded." };
    }

    [HttpPost]
    public async Task<GenericResponse<TaskResponse>> CreateTask(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await taskService.CreateTaskAsync(request, CurrentUserId, CurrentRoles, cancellationToken);
        return new GenericResponse<TaskResponse> { Status = true, Data = task, Message = "Task created." };
    }

    [HttpPut("{id:int}")]
    public async Task<GenericResponse<TaskResponse>> UpdateTask(int id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await taskService.UpdateTaskAsync(id, request, CurrentUserId, CurrentRoles, cancellationToken)
            ?? throw new KeyNotFoundException("Task was not found.");
        return new GenericResponse<TaskResponse> { Status = true, Data = task, Message = "Task updated." };
    }

    [HttpPatch("{id:int}/status")]
    public async Task<GenericResponse<TaskResponse>> UpdateStatus(int id, UpdateTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var task = await taskService.UpdateStatusAsync(id, request, CurrentUserId, CurrentRoles, cancellationToken)
            ?? throw new KeyNotFoundException("Task was not found.");
        return new GenericResponse<TaskResponse> { Status = true, Data = task, Message = "Task status updated." };
    }

    [HttpDelete("{id:int}")]
    public async Task<GenericResponse<bool>> DeleteTask(int id, CancellationToken cancellationToken)
    {
        var deleted = await taskService.DeleteTaskAsync(id, CurrentUserId, CurrentRoles, cancellationToken);
        if (!deleted) throw new KeyNotFoundException("Task was not found.");
        return new GenericResponse<bool> { Status = true, Data = true, Message = "Task deleted." };
    }

    private int CurrentUserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException("A valid user identity is required.");
    private IReadOnlyCollection<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray();
}
