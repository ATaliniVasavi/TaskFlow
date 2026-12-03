using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels;
using TaskFlow.CoreModels.Dtos.Dashboard;

namespace TaskFlow.API.Controllers;

[ApiController, Authorize, Route("api/v1/dashboard")]
public sealed class DashboardController(IDashboardService dashboard) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<GenericResponse<DashboardSummaryResponse>> Summary(CancellationToken ct)
    {
        var summary = await dashboard.GetSummaryAsync(UserId, Roles, ct);
        return new GenericResponse<DashboardSummaryResponse> { Status = true, Data = summary, Message = "Dashboard summary loaded." };
    }
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException();
    private IReadOnlyCollection<string> Roles => User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray();
}
