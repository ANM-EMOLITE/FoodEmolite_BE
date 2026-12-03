using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.Customer;
using FoodEmolite.Application.DTOs.Order;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/customers")]
public class CustomerController : BaseApiController
{
    private readonly ICustomerService _customerService;
    private readonly IOrderService _orderService;

    public CustomerController(ICustomerService customerService, IOrderService orderService)
    {
        _customerService = customerService;
        _orderService = orderService;
    }

    [HttpPost("agent/search")]
    public async Task<IActionResult> SearchAgentCustomers([FromBody] BaseSearchRequest<CustomerSearchRequest> request)
    {
        var result = await _customerService.GetAgentCustomersAsync(CurrentUserId!.Value, request);

        return Ok(result);
    }

    [HttpGet("agent/{refCode}")]
    public async Task<IActionResult> GetAgentCustomerDetail(string refCode, [FromQuery] bool isGuest = false)
        => Ok(await _customerService.GetAgentCustomerDetailAsync(CurrentUserId!.Value, refCode, isGuest));

    [HttpGet("agent/{refCode}/wallet-charge")]
    public async Task<IActionResult> GetWalletChargeInfo(string refCode, [FromQuery] bool isGuest = false, [FromQuery] string? keyword = null)
        => Ok(await _orderService.GetWalletChargeInfoAsync(CurrentUserId!.Value, refCode, isGuest, keyword));

    [Transactional]
    [HttpPut("agent/{refCode}/wallet-charge")]
    public async Task<IActionResult> ChargeWallet(string refCode, [FromBody] WalletChargeRequestDto request, [FromQuery] bool isGuest = false)
        => Ok(await _orderService.ChargeCustomerWalletAsync(CurrentUserId!.Value, CurrentUserRefCode!, refCode, isGuest, request.OrderId));
}
