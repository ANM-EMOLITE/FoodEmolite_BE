using FoodEmolite.Application.DTOs.Chatbot;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/chatbot")]
public class ChatbotController : BaseApiController
{
    private readonly ICustomerChatbotService _customerChatbotService;

    public ChatbotController(ICustomerChatbotService customerChatbotService)
    {
        _customerChatbotService = customerChatbotService;
    }

    [HttpGet("customer/status")]
    public IActionResult GetCustomerStatus()
        => Ok(BaseResponse<bool>.Success(_customerChatbotService.IsEnabled));

    [HttpPost("customer")]
    public async Task<IActionResult> SendCustomerMessage([FromBody] CustomerChatRequestDto request, CancellationToken cancellationToken)
        => Ok(await _customerChatbotService.SendAsync(request, CurrentUserId, GetClientIp(), cancellationToken));

    /// <summary>Server chạy sau proxy của Render nên IP thật của khách nằm trong X-Forwarded-For.</summary>
    private string GetClientIp()
    {
        var forwarded = Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim();
        return forwarded.Length > 0 ? forwarded : HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
