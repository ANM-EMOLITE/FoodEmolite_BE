using FoodEmolite.Shared.Responses;
using FoodEmolite.Application.Permissions;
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
    private readonly IStoreFinanceService _storeFinanceService;

    public OrderController(IOrderService orderService, IStoreFinanceService storeFinanceService)
    {
        _orderService = orderService;
        _storeFinanceService = storeFinanceService;
    }

    [Transactional]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequestDto request)
    {
        var result = await _orderService.CreateAsync(CurrentUserId!.Value, CurrentUserRefCode, request);

        return Ok(result);
    }

    [AllowAnonymous]
    [Transactional]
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

    [HttpGet("my/summary")]
    public async Task<IActionResult> GetMyOrderSummary()
        => Ok(await _orderService.GetMyOrderSummaryAsync(CurrentUserId!.Value));

    [AllowAnonymous]
    [HttpGet("guest/my/summary")]
    public async Task<IActionResult> GetGuestOrderSummary([FromQuery] string deviceId)
        => Ok(await _orderService.GetGuestOrderSummaryAsync(deviceId));

    [AllowAnonymous]
    [HttpGet("guest/my")]
    public async Task<IActionResult> GetGuestOrders([FromQuery] string deviceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _orderService.GetGuestOrdersAsync(deviceId, page, pageSize);
        return Ok(result);
    }

    [Transactional]
    [HttpPut("{id}/customer-cancel")]
    public async Task<IActionResult> CancelByCustomer(long id)
    {
        var result = await _orderService.CancelByCustomerAsync(id, CurrentUserId!.Value);
        return Ok(result);
    }

    [AllowAnonymous]
    [Transactional]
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
    [RequirePermission(Permission.OrderDetail)]
    [HttpGet("{id}/store")]
    public async Task<IActionResult> GetDetailByStore(long id)
    {
        var result = await _orderService.GetDetailByStoreAsync(id, CurrentUserId!.Value);

        return Ok(result);
    }

    [AgentValidation]
    [RequirePermission(Permission.OrderView, Permission.CustomerDetail, Permission.OrderReportView)]
    [HttpPost("store/search")]
    public async Task<IActionResult> GetByStoreRefCode([FromBody] BaseSearchRequest<OrderSearchRequest> request)
    {
        var result = await _orderService.GetByStoreRefCodeAsync(CurrentUserId!.Value, request);
        return Ok(result);
    }

    [AgentValidation]
    [Transactional]
    [RequirePermission(Permission.OrderConfirmPayment, Permission.DebtResolve)]
    [HttpPut("{id}/payment-status")]
    public async Task<IActionResult> UpdatePaymentStatus(long id, [FromBody] UpdatePaymentStatusRequestDto request)
    {
        // Chỉ có quyền xử lý ghi nợ: chỉ xác nhận được đơn khách đang nợ.
        if (!HasPermission(Permission.OrderConfirmPayment) && !await _storeFinanceService.HasOpenCustomerDebtAsync(id))
            return Ok(BaseResponse<string>.Fail("Bạn không có quyền xác nhận thanh toán đơn hàng này"));

        var response = await _orderService.UpdatePaymentStatusAsync(
            id,
            CurrentUserId!.Value,
            CurrentUserRefCode,
            request
        );

        return Ok(response);
    }

    [AgentValidation]
    [Transactional]
    [RequirePermission(Permission.OrderPrice)]
    [HttpPut("{id}/pay-later-price")]
    public async Task<IActionResult> UpdatePayLaterPrice(long id, [FromBody] UpdatePayLaterPriceRequestDto request)
    {
        var result = await _orderService.UpdatePayLaterPriceAsync(id, CurrentUserId!.Value, request);
        return Ok(result);
    }

    [AgentValidation]
    [RequirePermission(Permission.OrderCancel)]
    [HttpGet("{id}/cancel-impact")]
    public async Task<IActionResult> GetCancelImpact(long id)
    {
        var result = await _orderService.GetCancelImpactAsync(id, CurrentUserId!.Value);
        return Ok(result);
    }

    [AgentValidation]
    [Transactional]
    [RequirePermission(Permission.OrderCancel)]
    [HttpPut("{id}/cancel")]
    public async Task<IActionResult> CancelOrders(long id, [FromQuery] bool refundToWallet = false, [FromQuery] string? reason = null)
    {
        var result = await _orderService.CancelAsync(id, CurrentUserId.Value, CurrentUserRefCode, refundToWallet, reason);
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