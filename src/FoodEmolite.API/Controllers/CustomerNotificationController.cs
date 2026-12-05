using FoodEmolite.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Route("api/customer-notifications")]
public class CustomerNotificationController : BaseApiController
{
    private readonly ICustomerNotificationService _customerNotificationService;

    public CustomerNotificationController(ICustomerNotificationService customerNotificationService)
    {
        _customerNotificationService = customerNotificationService;
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await _customerNotificationService.GetMyAsync(CurrentUserId!.Value, page, pageSize));

    [Authorize]
    [HttpPut("my/read")]
    public async Task<IActionResult> MarkMyRead([FromQuery] string? type = null)
        => Ok(await _customerNotificationService.MarkMyReadAsync(CurrentUserId!.Value, type));

    [AllowAnonymous]
    [HttpGet("guest")]
    public async Task<IActionResult> GetGuest([FromQuery] string deviceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await _customerNotificationService.GetGuestAsync(deviceId, page, pageSize));

    [AllowAnonymous]
    [HttpPut("guest/read")]
    public async Task<IActionResult> MarkGuestRead([FromQuery] string deviceId, [FromQuery] string? type = null)
        => Ok(await _customerNotificationService.MarkGuestReadAsync(deviceId, type));
}
