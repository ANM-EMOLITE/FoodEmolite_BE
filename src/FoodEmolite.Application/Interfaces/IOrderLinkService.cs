using FoodEmolite.Application.DTOs.OrderLink;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IOrderLinkService
{
    Task<BaseTableResponse<OrderLinkResponseDto>> SearchAsync(long currentUserId, BaseSearchRequest<OrderLinkSearchRequest> request);

    Task<BaseResponse<OrderLinkResponseDto>> CreateAsync(long currentUserId, CreateOrderLinkRequestDto request);

    Task<BaseResponse<string>> PauseAsync(long currentUserId, long id);

    Task<BaseResponse<string>> ResumeAsync(long currentUserId, long id);

    Task<BaseResponse<string>> EndAsync(long currentUserId, long id);

    Task<BaseResponse<string>> ExtendAsync(long currentUserId, long id, int minutes);

    Task<BaseResponse<List<OrderLinkLogDto>>> GetLogsAsync(long currentUserId, long id);

    /// <summary>Khách mở link (không cần đăng nhập): trả cửa hàng + trạng thái link.</summary>
    Task<BaseResponse<ResolveOrderLinkResponseDto>> ResolveAsync(string code);

    /// <summary>Kiểm tra link còn dùng được để đặt đơn cho cửa hàng này. Trả (linkId, lỗi).</summary>
    Task<(long? LinkId, string? Error)> ValidateForOrderAsync(string? code, string storeRefCode);

    /// <summary>Job nền: chuyển các link quá hạn sang EXPIRED, ghi log System và bắn realtime.</summary>
    Task ExpireDueLinksAsync();
}
