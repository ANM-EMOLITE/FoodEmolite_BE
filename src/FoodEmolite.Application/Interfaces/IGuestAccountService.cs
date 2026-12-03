using FoodEmolite.Application.DTOs.Auth;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

/// <summary>Đồng bộ dữ liệu khách vãng lai (theo thiết bị) sang tài khoản thật.</summary>
public interface IGuestAccountService
{
    Task<BaseResponse<GuestSyncPreviewDto>> PreviewAsync(long accountId, string deviceId);

    Task<BaseResponse<GuestSyncResultDto>> SyncAsync(long accountId, string deviceId);
}
