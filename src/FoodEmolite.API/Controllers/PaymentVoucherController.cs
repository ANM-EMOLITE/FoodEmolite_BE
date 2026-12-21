using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.PaymentVouchers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/payment-vouchers")]
public class PaymentVoucherController : BaseApiController
{
    private readonly IPaymentVoucherService _paymentVoucherService;

    public PaymentVoucherController(IPaymentVoucherService paymentVoucherService)
    {
        _paymentVoucherService = paymentVoucherService;
    }

    [RequirePermission(Permission.VoucherView)]
    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] BaseSearchRequest<PaymentVoucherSearchRequest> request)
        => Ok(await _paymentVoucherService.SearchAsync(CurrentUserId!.Value, request));

    [Transactional]
    [RequirePermission(Permission.VoucherCreate)]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePaymentVoucherRequestDto request)
        => Ok(await _paymentVoucherService.CreatePaymentAsync(CurrentUserId!.Value, request));

    [Transactional]
    [RequirePermission(Permission.VoucherCancel)]
    [HttpPut("{id}/cancel")]
    public async Task<IActionResult> Cancel(long id)
        => Ok(await _paymentVoucherService.CancelPaymentAsync(CurrentUserId!.Value, id));
}
