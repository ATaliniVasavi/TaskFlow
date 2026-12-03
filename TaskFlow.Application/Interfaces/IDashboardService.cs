using TaskFlow.CoreModels.Dtos.Dashboard;

namespace TaskFlow.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync(int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);
}
