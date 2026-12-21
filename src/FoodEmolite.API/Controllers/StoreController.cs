using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.Store;
using FoodEmolite.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[Route("api/stores")]
public class StoreController : BaseApiController
{
    private readonly IStoreService _storeService;

    public StoreController(IStoreService storeService)
    {
        _storeService = storeService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _storeService.GetAllAsync(page, pageSize, isActive: true);
        return Ok(result);
    }

    [AgentValidation]
    [RequirePermission(Permission.PaymentMethodUpdate)]
    [HttpPut("my/payment-methods")]
    public async Task<IActionResult> UpdateMyPaymentMethods([FromBody] UpdateStorePaymentMethodsRequestDto request)
    {
        var result = await _storeService.UpdateMyPaymentMethodsAsync(CurrentUserId!.Value, request);
        return Ok(result);
    }

    // Không gắn AgentValidation: đại lý có cửa hàng bị ẩn vẫn phải gọi được để xin mở lại.
    [HttpPost("my/reopen-request")]
    public async Task<IActionResult> RequestReopen([FromBody] StoreReopenRequestDto request)
    {
        var result = await _storeService.RequestReopenAsync(CurrentUserId!.Value, request);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("ref/{refCode}")]
    public async Task<IActionResult> GetByRefCode(string refCode)
    {
        var result = await _storeService.GetByRefCodeAsync(refCode);
        return Ok(result);
    }
}