using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.Loyalty;
using FoodEmolite.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Route("api/loyalty")]
public class LoyaltyController : BaseApiController
{
    private readonly ILoyaltyService _loyaltyService;

    public LoyaltyController(ILoyaltyService loyaltyService)
    {
        _loyaltyService = loyaltyService;
    }

    [Authorize]
    [AgentValidation]
    [HttpGet("store/setting")]
    public async Task<IActionResult> GetSetting()
        => Ok(await _loyaltyService.GetSettingAsync(CurrentUserId!.Value));

    [Authorize]
    [AgentValidation]
    [HttpPut("store/setting")]
    public async Task<IActionResult> UpdateSetting([FromBody] LoyaltySettingDto request)
        => Ok(await _loyaltyService.UpdateSettingAsync(CurrentUserId!.Value, request));

    [Authorize]
    [AgentValidation]
    [HttpGet("store/rewards")]
    public async Task<IActionResult> GetRewards()
        => Ok(await _loyaltyService.GetRewardsAsync(CurrentUserId!.Value));

    [Authorize]
    [AgentValidation]
    [HttpPost("store/rewards")]
    public async Task<IActionResult> CreateReward([FromBody] SaveLoyaltyRewardRequestDto request)
        => Ok(await _loyaltyService.SaveRewardAsync(CurrentUserId!.Value, null, request));

    [Authorize]
    [AgentValidation]
    [HttpPut("store/rewards/{id}")]
    public async Task<IActionResult> UpdateReward(long id, [FromBody] SaveLoyaltyRewardRequestDto request)
        => Ok(await _loyaltyService.SaveRewardAsync(CurrentUserId!.Value, id, request));

    [Authorize]
    [AgentValidation]
    [HttpDelete("store/rewards/{id}")]
    public async Task<IActionResult> DeleteReward(long id)
        => Ok(await _loyaltyService.DeleteRewardAsync(CurrentUserId!.Value, id));

    [Authorize]
    [HttpGet("my/{storeRefCode}")]
    public async Task<IActionResult> GetMy(string storeRefCode)
        => Ok(await _loyaltyService.GetCustomerLoyaltyAsync(CurrentUserId!.Value, null, storeRefCode));

    [AllowAnonymous]
    [HttpGet("guest/{storeRefCode}")]
    public async Task<IActionResult> GetGuest(string storeRefCode, [FromQuery] string deviceId)
        => Ok(await _loyaltyService.GetCustomerLoyaltyAsync(null, deviceId, storeRefCode));

    [Authorize]
    [Transactional]
    [HttpPost("my/redeem")]
    public async Task<IActionResult> RedeemMy([FromBody] RedeemLoyaltyRewardRequestDto request)
        => Ok(await _loyaltyService.RedeemAsync(CurrentUserId!.Value, request));

    [AllowAnonymous]
    [Transactional]
    [HttpPost("guest/redeem")]
    public async Task<IActionResult> RedeemGuest([FromBody] RedeemLoyaltyRewardRequestDto request)
        => Ok(await _loyaltyService.RedeemAsync(null, request));
}
