using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.Review;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Route("api/order-reviews")]
public class OrderReviewController : BaseApiController
{
    private readonly IOrderReviewService _orderReviewService;

    public OrderReviewController(IOrderReviewService orderReviewService)
    {
        _orderReviewService = orderReviewService;
    }

    [Authorize]
    [Transactional]
    [HttpPost("my")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> CreateMy([FromForm] CreateOrderReviewRequestDto request)
        => Ok(await _orderReviewService.CreateMyAsync(CurrentUserId!.Value, request));

    [AllowAnonymous]
    [Transactional]
    [HttpPost("guest")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> CreateGuest([FromForm] CreateOrderReviewRequestDto request)
        => Ok(await _orderReviewService.CreateGuestAsync(request));

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] List<long> orderIds)
        => Ok(await _orderReviewService.GetMyByOrdersAsync(CurrentUserId!.Value, orderIds));

    [AllowAnonymous]
    [HttpGet("guest")]
    public async Task<IActionResult> GetGuest([FromQuery] string deviceId, [FromQuery] List<long> orderIds)
        => Ok(await _orderReviewService.GetGuestByOrdersAsync(deviceId, orderIds));

    [Authorize]
    [AgentValidation]
    [RequirePermission(Permission.ReviewView)]
    [HttpPost("store/search")]
    public async Task<IActionResult> Search([FromBody] BaseSearchRequest<OrderReviewSearchRequest> request)
        => Ok(await _orderReviewService.SearchForAgentAsync(CurrentUserId!.Value, request));

    [Authorize]
    [AgentValidation]
    [RequirePermission(Permission.ReviewView)]
    [HttpGet("store/summary")]
    public async Task<IActionResult> Summary()
        => Ok(await _orderReviewService.GetAgentSummaryAsync(CurrentUserId!.Value));

    [Authorize]
    [AgentValidation]
    [RequirePermission(Permission.ReviewView, Permission.OrderDetail)]
    [HttpGet("store/order/{orderId}")]
    public async Task<IActionResult> GetByOrder(long orderId)
        => Ok(await _orderReviewService.GetAgentByOrderAsync(CurrentUserId!.Value, orderId));
}
