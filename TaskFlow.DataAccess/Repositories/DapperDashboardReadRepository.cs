using System.Data;
using Dapper;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Dtos.Dashboard;
using TaskFlow.CoreModels.Enums;
using TaskStatus = TaskFlow.CoreModels.Enums.TaskStatus;

namespace TaskFlow.DataAccess.Repositories;

internal sealed class DapperDashboardReadRepository(TaskFlowDbContext db) : IDashboardReadRepository
{
    public async Task<DashboardSummaryResponse> GetSummaryAsync(int userId, IReadOnlyCollection<string> roles, DateOnly today, DateOnly weekStart, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
              COALESCE(SUM(CASE WHEN t.DueDate = @Today AND t.Status <> @Completed THEN 1 ELSE 0 END), 0) AS DueToday,
              COALESCE(SUM(CASE WHEN t.Status = @InProgress THEN 1 ELSE 0 END), 0) AS InProgress,
              COALESCE(SUM(CASE WHEN t.Status = @Completed AND t.CompletedAt >= @WeekStart THEN 1 ELSE 0 END), 0) AS CompletedThisWeek,
              COUNT(1) AS TotalTasks,
              COALESCE(SUM(CASE WHEN t.DueDate < @Today AND t.Status <> @Completed THEN 1 ELSE 0 END), 0) AS Overdue
            FROM dbo.Tasks AS t
            INNER JOIN dbo.Projects AS p ON p.Id = t.ProjectId
            WHERE @IsAdmin = 1 OR p.ManagerId = @UserId OR EXISTS
              (SELECT 1 FROM dbo.ProjectMembers AS pm WHERE pm.ProjectId = p.Id AND pm.UserId = @UserId);
            """;
        var connection = db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose) await connection.OpenAsync(cancellationToken);
        try
        {
            var row = await connection.QuerySingleAsync<DashboardSummaryResponse>(new CommandDefinition(sql, new
            {
                Today = today.ToDateTime(TimeOnly.MinValue), WeekStart = weekStart.ToDateTime(TimeOnly.MinValue), UserId = userId,
                IsAdmin = roles.Contains("Administrator", StringComparer.OrdinalIgnoreCase),
                Completed = (int)TaskStatus.Completed, InProgress = (int)TaskStatus.InProgress
            }, cancellationToken: cancellationToken));
            return row;
        }
        finally { if (shouldClose) await connection.CloseAsync(); }
    }
}
