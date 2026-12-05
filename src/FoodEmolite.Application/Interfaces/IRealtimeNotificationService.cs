using FoodEmolite.Application.DTOs.Realtime;

namespace FoodEmolite.Application.Interfaces;

public interface IRealtimeNotificationService
{
    Task NotifyNewOrderAsync(NewOrderNotificationDto notification);

    Task NotifyFoodQuantityChangedAsync(FoodQuantityChangedDto notification);

    Task NotifyPromotionStatusChangedAsync(PromotionStatusChangedDto notification);

    Task NotifyOrderLinkStatusChangedAsync(OrderLinkStatusChangedDto notification);

    /// <summary>Gửi riêng cho khách của đơn: tài khoản đăng nhập hoặc thiết bị của khách vãng lai.</summary>
    Task NotifyCustomerOrderStatusChangedAsync(long? accountId, string? deviceId, OrderStatusChangedDto notification);

    Task SendToCustomerAsync(long? accountId, string? deviceId, string eventName, object payload);

    Task SendToStoreGroupAsync(string storeRefCode, string eventName, object payload);
}
