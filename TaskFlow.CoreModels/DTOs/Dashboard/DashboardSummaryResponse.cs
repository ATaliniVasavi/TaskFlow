namespace TaskFlow.CoreModels.Dtos.Dashboard;

public sealed record DashboardSummaryResponse(
    int DueToday,
    int InProgress,
    int CompletedThisWeek,
    int TotalTasks,
    int Overdue);
