using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.ActivityLog;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/activity-logs")]
public class ActivityLogController : BaseApiController
{
    private readonly IActivityLogService _activityLogService;

    public ActivityLogController(IActivityLogService activityLogService)
    {
        _activityLogService = activityLogService;
    }

    [RequirePermission(Permission.ActivityView)]
    [HttpPost("store/search")]
    public async Task<IActionResult> SearchStore([FromBody] BaseSearchRequest<ActivityLogSearchRequest> request)
    {
        var result = await _activityLogService.SearchAuditLogAsync(CurrentUserId!.Value, request);
        return Ok(result);
    }
}
