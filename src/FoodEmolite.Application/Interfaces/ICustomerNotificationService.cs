using FoodEmolite.Application.DTOs.Notification;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface ICustomerNotificationService
{
    /// <summary>Lưu thông báo cho khách của đơn rồi đẩy realtime; đơn tại quầy không có khách thì bỏ qua.</summary>
    Task CreateForOrderAsync(Order order, string type, string? note = null);

    Task<BaseResponse<CustomerNotificationListDto>> GetMyAsync(long currentUserId, int page, int pageSize);

    Task<BaseResponse<CustomerNotificationListDto>> GetGuestAsync(string deviceId, int page, int pageSize);

    Task<BaseResponse<string>> MarkMyReadAsync(long currentUserId, string? type);

    Task<BaseResponse<string>> MarkGuestReadAsync(string deviceId, string? type);
}
