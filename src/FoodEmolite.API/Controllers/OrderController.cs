using FoodEmolite.API.Filters;
using FoodEmolite.Shared.Common;
using FoodEmolite.Application.DTOs.Order;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public class OrderController : BaseApiController
{
    private readonly IOrderService _orderService;

    public OrderController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequestDto request)
    {
        var result = await _orderService.CreateAsync(CurrentUserId!.Value, CurrentUserRefCode , request);

        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("guest")]
    public async Task<IActionResult> CreateGuest([FromBody] CreateGuestOrderRequestDto request)
    {
        var result = await _orderService.CreateGuestAsync(request);

        return Ok(result);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _orderService.GetMyOrdersAsync(
            CurrentUserId!.Value,
            page,
            pageSize);

        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("guest/my")]
    public async Task<IActionResult> GetGuestOrders([FromQuery] string deviceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _orderService.GetGuestOrdersAsync(deviceId, page, pageSize);
        return Ok(result);
    }

    [HttpPut("{id}/customer-cancel")]
    public async Task<IActionResult> CancelByCustomer(long id)
    {
        var result = await _orderService.CancelByCustomerAsync(id, CurrentUserId!.Value);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPut("{id}/guest-cancel")]
    public async Task<IActionResult> CancelByGuest(long id, [FromQuery] string deviceId)
    {
        var result = await _orderService.CancelByGuestAsync(id, deviceId);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetDetail(long id)
    {
        var result = await _orderService.GetDetailAsync(
            id,
            CurrentUserId!.Value);

        return Ok(result);
    }

    /// <summary>Chi tiết đơn hàng cho đại lý — lọc theo cửa hàng của đại lý (không phải theo khách hàng đặt đơn).</summary>
    [AgentValidation]
    [HttpGet("{id}/store")]
    public async Task<IActionResult> GetDetailByStore(long id)
    {
        var result = await _orderService.GetDetailByStoreAsync(id, CurrentUserId!.Value);

        return Ok(result);
    }

    [AgentValidation]
    [HttpPost("store/search")]
    public async Task<IActionResult> GetByStoreRefCode([FromBody] BaseSearchRequest<OrderSearchRequest> request)
    {
        var result = await _orderService.GetByStoreRefCodeAsync(CurrentUserId!.Value, request);
        return Ok(result);
    }

    [AgentValidation]
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(long id, [FromBody] UpdateOrderStatusRequestDto request)
    {
        var result = await _orderService.UpdateStatusAsync(
            id,
            CurrentUserId!.Value, CurrentUserRefCode,
            request);

        return Ok(result);
    }

    [AgentValidation]
    [HttpPut("{id}/payment-status")]
    public async Task<IActionResult> UpdatePaymentStatus(long id, [FromBody] UpdatePaymentStatusRequestDto request)
    {

        var response = await _orderService.UpdatePaymentStatusAsync(
            id,
            CurrentUserId!.Value,
            CurrentUserRefCode,
            request
        );

        return Ok(response);
    }

    [AgentValidation]
    [HttpPut("{id}/pay-later-price")]
    public async Task<IActionResult> UpdatePayLaterPrice(long id, [FromBody] UpdatePayLaterPriceRequestDto request)
    {
        var result = await _orderService.UpdatePayLaterPriceAsync(id, CurrentUserId!.Value, request);
        return Ok(result);
    }

    [AgentValidation]
    [HttpGet("{id}/cancel-impact")]
    public async Task<IActionResult> GetCancelImpact(long id)
    {
        var result = await _orderService.GetCancelImpactAsync(id, CurrentUserId!.Value);
        return Ok(result);
    }

    [AgentValidation]
    [HttpPut("{id}/cancel")]
    public async Task<IActionResult> CancelOrders(long id)
    {
        var result = await _orderService.CancelAsync(id, CurrentUserId.Value, CurrentUserRefCode);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{orderCode}/payment-status")]
    public async Task<IActionResult> GetPaymentStatus(string orderCode)
    {
        var result = await _orderService.GetPaymentStatusAsync(orderCode);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("pending-order")]
    public async Task<IActionResult> CheckPendingOrder([FromQuery] string deviceId)
    {
        var result = await _orderService.CheckPendingOrderAsync(deviceId);

        return Ok(result);
    }
}