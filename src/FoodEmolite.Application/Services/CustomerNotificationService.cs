using FoodEmolite.Application.DTOs.Notification;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Services;

public class CustomerNotificationService : ICustomerNotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRealtimeNotificationService _realtimeNotificationService;

    public CustomerNotificationService(IUnitOfWork unitOfWork, IRealtimeNotificationService realtimeNotificationService)
    {
        _unitOfWork = unitOfWork;
        _realtimeNotificationService = realtimeNotificationService;
    }

    public async Task CreateForOrderAsync(Order order, string type, string? note = null)
    {
        if ((order.OrderSource == OrderSource.Pos && order.PaymentMethod != "WALLET") || (order.CustomerAccountId == null && order.CustomerId == null))
            return;

        var notification = new CustomerNotification
        {
            CustomerAccountId = order.CustomerAccountId,
            CustomerId = order.CustomerAccountId == null ? order.CustomerId : null,
            StoreRefCode = order.StoreRefCode,
            StoreName = await _unitOfWork.GetRepository<Store>().Query().AsNoTracking()
                .Where(x => x.RefCode == order.StoreRefCode).Select(x => x.StoreName).FirstOrDefaultAsync(),
            Type = type,
            OrderId = order.Id,
            OrderCode = order.OrderCode,
            TotalAmount = order.TotalAmount,
            Note = note,
            CreatedAt = DateTimeHelper.VnNow
        };

        await _unitOfWork.GetRepository<CustomerNotification>().AddAsync(notification);
        await _unitOfWork.SaveChangesAsync();

        var deviceId = notification.CustomerId == null
            ? null
            : await _unitOfWork.GetRepository<Customer>().Query().AsNoTracking()
                .Where(x => x.Id == notification.CustomerId).Select(x => x.DeviceId).FirstOrDefaultAsync();

        await _realtimeNotificationService.SendToCustomerAsync(notification.CustomerAccountId, deviceId, "CustomerNotification", ToDto(notification));
    }

    public Task<BaseResponse<CustomerNotificationListDto>> GetMyAsync(long currentUserId, int page, int pageSize)
        => ListAsync(MyQuery(currentUserId), page, pageSize);

    public Task<BaseResponse<CustomerNotificationListDto>> GetGuestAsync(string deviceId, int page, int pageSize)
        => ListAsync(GuestQuery(deviceId), page, pageSize);

    public Task<BaseResponse<string>> MarkMyReadAsync(long currentUserId, string? type)
        => MarkReadAsync(MyQuery(currentUserId), type);

    public Task<BaseResponse<string>> MarkGuestReadAsync(string deviceId, string? type)
        => MarkReadAsync(GuestQuery(deviceId), type);

    private IQueryable<CustomerNotification> MyQuery(long accountId)
        => _unitOfWork.GetRepository<CustomerNotification>().Query().Where(x => x.CustomerAccountId == accountId);

    private IQueryable<CustomerNotification> GuestQuery(string deviceId)
    {
        var customerIds = _unitOfWork.GetRepository<Customer>().Query()
            .Where(x => !string.IsNullOrWhiteSpace(deviceId) && x.DeviceId == deviceId)
            .Select(x => (long?)x.Id);

        return _unitOfWork.GetRepository<CustomerNotification>().Query()
            .Where(x => x.CustomerAccountId == null && customerIds.Contains(x.CustomerId));
    }

    private static async Task<BaseResponse<CustomerNotificationListDto>> ListAsync(IQueryable<CustomerNotification> query, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);
        query = query.AsNoTracking();

        var items = await query
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        return BaseResponse<CustomerNotificationListDto>.Success(new CustomerNotificationListDto
        {
            Items = items.Select(ToDto).ToList(),
            TotalRecords = await query.CountAsync(),
            UnreadCount = await query.CountAsync(x => !x.IsRead),
            UnreadCancelledCount = await query.CountAsync(x => !x.IsRead && x.Type == CustomerNotificationTypes.OrderCancelled)
        });
    }

    private static async Task<BaseResponse<string>> MarkReadAsync(IQueryable<CustomerNotification> query, string? type)
    {
        var now = DateTimeHelper.VnNow;

        await query
            .Where(x => !x.IsRead && (type == null || x.Type == type))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsRead, true)
                .SetProperty(x => x.ReadAt, now));

        return BaseResponse<string>.Success("OK");
    }

    private static CustomerNotificationDto ToDto(CustomerNotification x) => new()
    {
        Id = x.Id,
        Type = x.Type,
        StoreRefCode = x.StoreRefCode,
        StoreName = x.StoreName,
        OrderId = x.OrderId,
        OrderCode = x.OrderCode,
        TotalAmount = x.TotalAmount,
        Note = x.Note,
        IsRead = x.IsRead,
        CreatedAt = x.CreatedAt
    };
}
