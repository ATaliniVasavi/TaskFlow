using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Dtos.Dashboard;

namespace TaskFlow.Business.Services;

public sealed class DashboardService(IDashboardReadRepository reader) : IDashboardService
{
    public Task<DashboardSummaryResponse> GetSummaryAsync(int userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        return reader.GetSummaryAsync(userId, roles, today, weekStart, cancellationToken);
    }
}
