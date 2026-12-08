using FoodEmolite.Application.DTOs.Email;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Application.Templates;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodEmolite.Application.Services;

public class CustomerOrderEmailService : ICustomerOrderEmailService
{
    private const char ReasonSeparator = '|';

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CustomerOrderEmailService> _logger;
    private readonly string _webUrl;

    public CustomerOrderEmailService(IServiceScopeFactory scopeFactory, ILogger<CustomerOrderEmailService> logger, IOptions<EmailSettingsDto> settings)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _webUrl = settings.Value.FoodWebUrl;
    }

    public void QueueOrder(long orderId, CustomerOrderEmailKind kind) => Run(orderId, async (unitOfWork, emailService, email, order) =>
    {
        if (kind == CustomerOrderEmailKind.Paid)
            order.PointsEarned = await unitOfWork.GetRepository<LoyaltyTransaction>().Query()
                .Where(x => x.OrderId == orderId && x.Type == LoyaltyTransactionType.Order)
                .SumAsync(x => x.Points);

        var (subject, html) = kind switch
        {
            CustomerOrderEmailKind.Paid => ($"Đơn #{order.OrderCode} đã thanh toán thành công", CustomerOrderEmailTemplate.Paid(order, _webUrl)),
            CustomerOrderEmailKind.CancelledByStore => ($"Đơn #{order.OrderCode} đã bị huỷ", CustomerOrderEmailTemplate.Cancelled(order, _webUrl)),
            CustomerOrderEmailKind.CancelledByCustomer => ($"Bạn đã huỷ đơn #{order.OrderCode}", CustomerOrderEmailTemplate.CancelledByCustomer(order, _webUrl)),
            _ => ($"{order.StoreName} đã nhận đơn #{order.OrderCode}", CustomerOrderEmailTemplate.Created(order, _webUrl))
        };

        await emailService.SendEmailAsync(new[] { email }, subject, html);
    }, $"đơn {kind}");

    public void QueueReview(long reviewId, int pointsEarned) => _ = Task.Run(async () =>
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var review = await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().GetRepository<OrderReview>().Query()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == reviewId);

            if (review is null)
                return;

            var data = new OrderReviewEmailData
            {
                Rating = review.Rating,
                Comment = review.Comment,
                Reasons = string.IsNullOrWhiteSpace(review.Reasons) ? new List<string>() : review.Reasons.Split(ReasonSeparator).ToList(),
                PointsEarned = pointsEarned
            };

            Run(review.OrderId, async (_, emailService, email, order) =>
            {
                var subject = data.Rating >= 4 ? $"Cảm ơn bạn đã đánh giá {order.StoreName}" : $"{order.StoreName} xin lỗi vì trải nghiệm chưa tốt";
                await emailService.SendEmailAsync(new[] { email }, subject, CustomerOrderEmailTemplate.Reviewed(order, data, _webUrl));
            }, "đánh giá");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gửi mail đánh giá {ReviewId} thất bại", reviewId);
        }
    });

    private void Run(long orderId, Func<IUnitOfWork, IEmailService, string, OrderEmailData, Task> send, string label) => _ = Task.Run(async () =>
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var order = await unitOfWork.GetRepository<Order>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == orderId);

            if (order?.CustomerAccountId is not long accountId)
                return;

            var store = await unitOfWork.GetRepository<Store>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.RefCode == order.StoreRefCode);
            var account = await unitOfWork.GetRepository<Account>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == accountId);

            if (store is null || store.OwnerAccountId == accountId || string.IsNullOrWhiteSpace(account?.Email))
                return;

            var fullName = await unitOfWork.GetRepository<AccountProfile>().Query().AsNoTracking()
                .Where(x => x.AccountId == accountId)
                .Select(x => x.FullName)
                .FirstOrDefaultAsync();

            var items = await unitOfWork.GetRepository<OrderItem>().Query().AsNoTracking()
                .Where(x => x.OrderId == orderId)
                .Join(unitOfWork.GetRepository<StoreFood>().Query(), item => item.StoreFoodId, food => food.Id,
                    (item, food) => new OrderEmailItem { FoodName = food.FoodName, Quantity = item.Quantity, TotalPrice = item.TotalPrice })
                .ToListAsync();

            var data = new OrderEmailData
            {
                CustomerName = string.IsNullOrWhiteSpace(fullName) ? account.Username : fullName,
                StoreName = store.StoreName,
                StoreAddress = store.Address,
                StorePhone = store.PhoneNumber,
                StoreRefCode = store.RefCode!,
                OrderId = order.Id,
                OrderCode = order.OrderCode,
                CreatedAt = order.CreatedAt,
                IsDelivery = order.OrderType == OrderType.Delivery,
                PaymentMethod = order.PaymentMethod,
                DeliveryAddress = string.Join(", ", new[] { order.DeliveryStreet, order.DeliveryWardName, order.DeliveryProvinceName }.Where(x => !string.IsNullOrWhiteSpace(x))),
                Note = order.Note,
                CancelReason = order.CancelReason,
                LoyaltyDiscount = order.LoyaltyDiscount,
                TotalAmount = order.TotalAmount,
                Items = items
            };

            await send(unitOfWork, scope.ServiceProvider.GetRequiredService<IEmailService>(), account.Email, data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gửi mail {Label} cho đơn {OrderId} thất bại", label, orderId);
        }
    });
}
