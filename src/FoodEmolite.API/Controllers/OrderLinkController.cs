using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.OrderLink;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/order-links")]
public class OrderLinkController : BaseApiController
{
    private readonly IOrderLinkService _orderLinkService;

    public OrderLinkController(IOrderLinkService orderLinkService)
    {
        _orderLinkService = orderLinkService;
    }

    [RequirePermission(Permission.OrderLinkView)]
    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] BaseSearchRequest<OrderLinkSearchRequest> request)
    {
        var result = await _orderLinkService.SearchAsync(CurrentUserId!.Value, request);

        return Ok(result);
    }

    [RequirePermission(Permission.OrderLinkCreate)]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderLinkRequestDto request)
    {
        var result = await _orderLinkService.CreateAsync(CurrentUserId!.Value, request);

        return Ok(result);
    }

    [RequirePermission(Permission.OrderLinkPause)]
    [HttpPut("{id}/pause")]
    public async Task<IActionResult> Pause(long id)
    {
        var result = await _orderLinkService.PauseAsync(CurrentUserId!.Value, id);

        return Ok(result);
    }

    [RequirePermission(Permission.OrderLinkPause)]
    [HttpPut("{id}/resume")]
    public async Task<IActionResult> Resume(long id)
    {
        var result = await _orderLinkService.ResumeAsync(CurrentUserId!.Value, id);

        return Ok(result);
    }

    [RequirePermission(Permission.OrderLinkExtend)]
    [HttpPut("{id}/extend")]
    public async Task<IActionResult> Extend(long id, [FromBody] ExtendOrderLinkRequestDto request)
    {
        var result = await _orderLinkService.ExtendAsync(CurrentUserId!.Value, id, request.Minutes);

        return Ok(result);
    }

    [RequirePermission(Permission.OrderLinkEnd)]
    [HttpPut("{id}/end")]
    public async Task<IActionResult> End(long id)
    {
        var result = await _orderLinkService.EndAsync(CurrentUserId!.Value, id);

        return Ok(result);
    }

    [RequirePermission(Permission.OrderLinkView)]
    [HttpGet("{id}/logs")]
    public async Task<IActionResult> GetLogs(long id)
    {
        var result = await _orderLinkService.GetLogsAsync(CurrentUserId!.Value, id);

        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("resolve/{code}")]
    public async Task<IActionResult> Resolve(string code)
    {
        var result = await _orderLinkService.ResolveAsync(code);

        return Ok(result);
    }
}
