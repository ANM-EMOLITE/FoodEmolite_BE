using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.Revenue;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/revenue")]
public class RevenueController : BaseApiController
{
    private readonly IRevenueService _revenueService;

    public RevenueController(IRevenueService revenueService)
    {
        _revenueService = revenueService;
    }

    [RequirePermission(Permission.RevenueView, Permission.DashboardView)]
    [HttpGet("agent")]
    public async Task<IActionResult> GetAgentRevenue([FromQuery] RevenueQueryDto request)
    {
        var result = await _revenueService.GetAgentRevenueAsync(
            CurrentUserId!.Value,
            request);

        return Ok(result);
    }

    [RequirePermission(Permission.RevenueView, Permission.OrderReportView, Permission.DashboardView)]
    [HttpGet("agent/top-products")]
    public async Task<IActionResult> GetAgentTopProducts([FromQuery] RevenueQueryDto request, [FromQuery] int top = 10)
    {
        var result = await _revenueService.GetAgentTopSellingProductsAsync(CurrentUserId!.Value, request, top);
        return Ok(result);
    }

    [RequirePermission(Permission.DashboardView)]
    [HttpGet("agent/dashboard")]
    public async Task<IActionResult> GetAgentDashboard([FromQuery] RevenueQueryDto request)
    {
        var result = await _revenueService.GetAgentDashboardAsync(CurrentUserId!.Value, request);
        return Ok(result);
    }

    [RequirePermission(Permission.OrderReportView, Permission.RevenueView)]
    [HttpPost("agent/products/search")]
    public async Task<IActionResult> SearchAgentProductRevenue([FromBody] BaseSearchRequest<ProductRevenueSearchRequest> request)
    {
        var result = await _revenueService.GetAgentProductRevenueAsync(CurrentUserId!.Value, request);
        return Ok(result);
    }

}