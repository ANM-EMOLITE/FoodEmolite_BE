using FoodEmolite.API.Hubs;
using FoodEmolite.Application.DTOs.Realtime;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace FoodEmolite.API.Services;

public class RealtimeNotificationService : IRealtimeNotificationService
{
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RealtimeNotificationService> _logger;

    public RealtimeNotificationService(IHubContext<NotificationHub> hubContext, IUnitOfWork unitOfWork, ILogger<RealtimeNotificationService> logger)
    {
        _hubContext = hubContext;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public Task NotifyNewOrderAsync(NewOrderNotificationDto notification)
    {
        return SendToStoreGroupAsync(notification.StoreRefCode, "NewOrder", notification);
    }

    public async Task NotifyFoodQuantityChangedAsync(FoodQuantityChangedDto notification)
    {
        await SendToStoreGroupAsync(notification.StoreRefCode, "FoodQuantityChanged", notification);
        await SendToPublicStoreGroupAsync(notification.StoreRefCode, "FoodQuantityChanged", notification);
    }

    public async Task NotifyPromotionStatusChangedAsync(PromotionStatusChangedDto notification)
    {
        await SendToStoreGroupAsync(notification.StoreRefCode, "PromotionStatusChanged", notification);
        await SendToPublicStoreGroupAsync(notification.StoreRefCode, "PromotionStatusChanged", notification);
    }

    public async Task NotifyOrderLinkStatusChangedAsync(OrderLinkStatusChangedDto notification)
    {
        await SendToStoreGroupAsync(notification.StoreRefCode, "OrderLinkStatusChanged", notification);
        await SendToPublicStoreGroupAsync(notification.StoreRefCode, "OrderLinkStatusChanged", notification);
    }

    public Task NotifyCustomerOrderStatusChangedAsync(long? accountId, string? deviceId, OrderStatusChangedDto notification)
        => SendToCustomerAsync(accountId, deviceId, "OrderStatusChanged", notification);

    public Task SendToCustomerAsync(long? accountId, string? deviceId, string eventName, object payload)
    {
        var group = accountId != null
            ? NotificationHub.CustomerAccountGroupName(accountId.Value)
            : !string.IsNullOrWhiteSpace(deviceId) ? NotificationHub.GuestDeviceGroupName(deviceId) : null;

        return group == null
            ? Task.CompletedTask
            : SendAfterCommitAsync(group, eventName, payload);
    }

    private Task SendAfterCommitAsync(string group, string eventName, object payload)
        => _unitOfWork.RunAfterCommitAsync(async () =>
        {
            try
            {
                await _hubContext.Clients.Group(group).SendAsync(eventName, payload);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gửi realtime {EventName} thất bại", eventName);
            }
        });

    public Task SendToStoreGroupAsync(string storeRefCode, string eventName, object payload)
    {
        if (string.IsNullOrWhiteSpace(storeRefCode))
            return Task.CompletedTask;

        return SendAfterCommitAsync(NotificationHub.StoreGroupName(storeRefCode), eventName, payload);
    }

    private Task SendToPublicStoreGroupAsync(string storeRefCode, string eventName, object payload)
    {
        if (string.IsNullOrWhiteSpace(storeRefCode))
            return Task.CompletedTask;

        return SendAfterCommitAsync(NotificationHub.PublicStoreGroupName(storeRefCode), eventName, payload);
    }
}
