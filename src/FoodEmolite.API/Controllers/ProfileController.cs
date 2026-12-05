using FoodEmolite.Application.DTOs.Profile;
using FoodEmolite.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/profile")]
    public class ProfileController : BaseApiController
    {
        private readonly IProfileService _profileService;

        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            var result = await _profileService.GetMyProfileAsync(CurrentUserId!.Value);
            return Ok(result);
        }

        [AllowAnonymous]
        [HttpGet("guest-profile")]
        public async Task<IActionResult> GetGuestProfile([FromQuery] string deviceId)
        {
            var result = await _profileService.GetGuestProfileAsync(deviceId);

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPut("guest-profile")]
        public async Task<IActionResult> UpdateGuestProfile([FromBody] UpdateGuestProfileRequestDto request)
        {
            var result = await _profileService.UpdateGuestProfile(request);

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpGet("store-payment/{orderCode}")]
        public async Task<IActionResult> GetStorePaymentInfo(string orderCode)
        {
            var result = await _profileService.GetStorePaymentInfoAsync(orderCode);

            return Ok(result);
        }

        [HttpPost("account-profile")]
        public async Task<IActionResult> CreateAccountProfile([FromForm] CreateAccountProfileRequestDto request)
        {
            var result = await _profileService.CreateAccountProfileAsync(
                CurrentUserId!.Value,
                CurrentUserRefCode!,
                request);

            return Ok(result);
        }

        [HttpPut("account-profile")]
        public async Task<IActionResult> UpdateAccountProfile([FromForm] UpdateAccountProfileRequestDto request)
        {
            var result = await _profileService.UpdateAccountProfileAsync(
                CurrentUserId!.Value, CurrentUserRefCode!,
                request);

            return Ok(result);
        }

        [HttpPost("bank-accounts")]
        public async Task<IActionResult> CreateBankAccount([FromBody] CreateBankAccountRequestDto request)
        {
            var result = await _profileService.CreateBankAccountAsync(
                 CurrentUserId!.Value,
                CurrentUserRefCode!,
                request);

            return Ok(result);
        }

        [HttpPut("bank-accounts")]
        public async Task<IActionResult> UpdateBankAccount([FromBody] UpdateBankAccountRequestDto request)
        {
            var result = await _profileService.UpdateBankAccountAsync(
                CurrentUserId!.Value,
                CurrentUserRefCode!,
                request);

            return Ok(result);
        }

        [HttpDelete("bank-accounts/{id}")]
        public async Task<IActionResult> DeleteBankAccount(long id)
        {
            var result = await _profileService.DeleteBankAccountAsync(CurrentUserId!.Value, id);

            return Ok(result);
        }
    }
}
