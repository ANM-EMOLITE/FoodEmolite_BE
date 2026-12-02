using FoodEmolite.Application.DTOs.Wallet;
using FoodEmolite.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/wallet")]
public class WalletController : BaseApiController
{
    private readonly IWalletService _walletService;

    public WalletController(IWalletService walletService)
    {
        _walletService = walletService;
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyWallet([FromQuery] string? deviceId)
        => Ok(await _walletService.GetMyWalletAsync(CurrentUserId, deviceId));

    [HttpPost("topups")]
    public async Task<IActionResult> CreateTopup([FromBody] CreateWalletTopupRequestDto request)
        => Ok(await _walletService.CreateTopupAsync(CurrentUserId, request));

    [HttpGet("topups/{code}")]
    public async Task<IActionResult> GetTopup(string code, [FromQuery] string? deviceId)
        => Ok(await _walletService.GetTopupAsync(CurrentUserId, deviceId, code));

    [HttpPut("topups/{code}/cancel")]
    public async Task<IActionResult> CancelTopup(string code, [FromQuery] string? deviceId)
        => Ok(await _walletService.CancelTopupAsync(CurrentUserId, deviceId, code));
}
