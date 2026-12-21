using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.StoreFinance;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/store-finance")]
public class StoreFinanceController : BaseApiController
{
    private readonly IStoreFinanceService _storeFinanceService;

    public StoreFinanceController(IStoreFinanceService storeFinanceService)
    {
        _storeFinanceService = storeFinanceService;
    }

    [RequirePermission(Permission.BalanceView)]
    [HttpGet("balance")]
    public async Task<IActionResult> GetBalance()
        => Ok(await _storeFinanceService.GetMyBalanceAsync(CurrentUserId!.Value));

    [RequirePermission(Permission.BalanceView)]
    [HttpPost("balance/transactions/search")]
    public async Task<IActionResult> SearchBalanceTransactions([FromBody] BaseSearchRequest<StoreBalanceTransactionSearchRequest> request)
        => Ok(await _storeFinanceService.SearchMyBalanceTransactionsAsync(CurrentUserId!.Value, request));

    [RequirePermission(Permission.DebtView)]
    [HttpPost("debts/search")]
    public async Task<IActionResult> SearchDebts([FromBody] BaseSearchRequest<OrderDebtSearchRequest> request)
        => Ok(await _storeFinanceService.SearchMyDebtsAsync(CurrentUserId!.Value, request));

    [RequirePermission(Permission.DebtView)]
    [HttpGet("debts/summary")]
    public async Task<IActionResult> GetDebtSummary()
        => Ok(await _storeFinanceService.GetMyDebtSummaryAsync(CurrentUserId!.Value));

    [Transactional]
    [RequirePermission(Permission.DebtResolve)]
    [HttpPut("debts/{id}/resolve")]
    public async Task<IActionResult> ResolveStoreDebt(long id, [FromBody] ResolveStoreDebtRequestDto request)
        => Ok(await _storeFinanceService.ResolveStoreOwesAsync(CurrentUserId!.Value, id, request));
}
