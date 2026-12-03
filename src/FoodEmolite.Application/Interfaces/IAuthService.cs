using FoodEmolite.Application.DTOs.Auth;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces
{
    public interface IAuthService
    {
        Task<BaseResponse<string>>RegisterAsync(RegisterRequest request);

        Task<BaseResponse<LoginResponse>>LoginAsync(LoginRequest request);

        /// <summary>Đăng nhập lại bằng thiết bị đã đồng bộ khách vãng lai vào tài khoản.</summary>
        Task<BaseResponse<LoginResponse>> DeviceLoginAsync(DeviceLoginRequestDto request);

        Task<BaseResponse<CurrentUserResponse>>VerifyAsync(long userId);

        Task<BaseResponse<bool>> CheckEmailAsync(string email);

        Task<BaseResponse<string>> ChangePasswordAsync(long userId, ChangePasswordRequest request);
    }
}
