using TaskFlow.CoreModels.Dtos.Tasks;
using TaskFlow.CoreModels.Dtos.Shared;

namespace TaskFlow.Application.Interfaces;

public interface ITaskService
{
    Task<PagedResult<TaskResponse>> GetTasksAsync(int userId, IReadOnlyCollection<string> roles, int? projectId, int? assigneeId,
        TaskFlow.CoreModels.Enums.TaskStatus? status, TaskFlow.CoreModels.Enums.TaskPriority? priority, string? search, string? sort,
        int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TaskResponse?> GetTaskAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<TaskResponse> CreateTaskAsync(CreateTaskRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<TaskResponse?> UpdateTaskAsync(int id, UpdateTaskRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<TaskResponse?> UpdateStatusAsync(int id, UpdateTaskStatusRequest request, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
    Task<bool> DeleteTaskAsync(int id, int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
}
