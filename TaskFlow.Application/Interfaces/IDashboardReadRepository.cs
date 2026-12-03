using TaskFlow.CoreModels.Dtos.Dashboard;

namespace TaskFlow.Application.Interfaces;

public interface IDashboardReadRepository
{
    Task<DashboardSummaryResponse> GetSummaryAsync(int userId, IReadOnlyCollection<string> roles, DateOnly today, DateOnly weekStart, CancellationToken cancellationToken = default);
}
