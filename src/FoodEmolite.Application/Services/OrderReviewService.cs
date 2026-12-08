using FoodEmolite.Application.DTOs.Review;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Services;

public class OrderReviewService : IOrderReviewService
{
    private const int MaxImages = 3;
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const char Separator = '|';

    private readonly IUnitOfWork _unitOfWork;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly ILoyaltyService _loyaltyService;
    private readonly ICustomerOrderEmailService _customerOrderEmailService;

    public OrderReviewService(IUnitOfWork unitOfWork, ICloudinaryService cloudinaryService, ILoyaltyService loyaltyService, ICustomerOrderEmailService customerOrderEmailService)
    {
        _customerOrderEmailService = customerOrderEmailService;
        _loyaltyService = loyaltyService;
        _unitOfWork = unitOfWork;
        _cloudinaryService = cloudinaryService;
    }

    public async Task<BaseResponse<OrderReviewDto>> CreateMyAsync(long currentUserId, CreateOrderReviewRequestDto request)
    {
        var order = await _unitOfWork.GetRepository<Order>()
            .FirstOrDefaultAsync(x => x.Id == request.OrderId && x.CustomerAccountId == currentUserId);

        return await CreateAsync(order, request);
    }

    public async Task<BaseResponse<OrderReviewDto>> CreateGuestAsync(CreateOrderReviewRequestDto request)
    {
        var customerId = await GuestCustomerIdAsync(request.DeviceId);

        var order = customerId == null ? null : await _unitOfWork.GetRepository<Order>()
            .FirstOrDefaultAsync(x => x.Id == request.OrderId && x.CustomerAccountId == null && x.CustomerId == customerId);

        return await CreateAsync(order, request);
    }

    public async Task<BaseResponse<List<OrderReviewDto>>> GetMyByOrdersAsync(long currentUserId, List<long> orderIds)
    {
        var query = _unitOfWork.GetRepository<OrderReview>().Query()
            .Where(x => x.CustomerAccountId == currentUserId && orderIds.Contains(x.OrderId));

        return BaseResponse<List<OrderReviewDto>>.Success(await MapAsync(query));
    }

    public async Task<BaseResponse<List<OrderReviewDto>>> GetGuestByOrdersAsync(string deviceId, List<long> orderIds)
    {
        var customerId = await GuestCustomerIdAsync(deviceId);

        if (customerId == null)
            return BaseResponse<List<OrderReviewDto>>.Success(new List<OrderReviewDto>());

        var query = _unitOfWork.GetRepository<OrderReview>().Query()
            .Where(x => x.CustomerAccountId == null && x.CustomerId == customerId && orderIds.Contains(x.OrderId));

        return BaseResponse<List<OrderReviewDto>>.Success(await MapAsync(query));
    }

    public async Task<BaseTableResponse<OrderReviewDto>> SearchForAgentAsync(long currentUserId, BaseSearchRequest<OrderReviewSearchRequest> request)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store == null)
            return new BaseTableResponse<OrderReviewDto> { Items = new List<OrderReviewDto>(), Page = page, PageSize = pageSize };

        var rating = request.SearchParams?.Rating;
        var query = _unitOfWork.GetRepository<OrderReview>().Query()
            .Where(x => x.StoreRefCode == store.RefCode && (rating == null || x.Rating == rating));

        var total = await query.CountAsync();
        var items = await MapAsync(query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize));

        return new BaseTableResponse<OrderReviewDto> { Items = items, Page = page, PageSize = pageSize, TotalRecords = total };
    }

    public async Task<BaseResponse<OrderReviewSummaryDto>> GetAgentSummaryAsync(long currentUserId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store == null)
            return BaseResponse<OrderReviewSummaryDto>.Fail("Store not found");

        var counts = await _unitOfWork.GetRepository<OrderReview>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode)
            .GroupBy(x => x.Rating)
            .Select(g => new { Rating = (int)g.Key, Count = g.Count() })
            .ToListAsync();

        var total = counts.Sum(x => x.Count);

        return BaseResponse<OrderReviewSummaryDto>.Success(new OrderReviewSummaryDto
        {
            TotalReviews = total,
            AverageRating = total == 0 ? 0 : Math.Round((decimal)counts.Sum(x => x.Rating * x.Count) / total, 1),
            RatingCounts = Enumerable.Range(1, 5).ToDictionary(star => star, star => counts.FirstOrDefault(x => x.Rating == star)?.Count ?? 0)
        });
    }

    public async Task<BaseResponse<OrderReviewDto?>> GetAgentByOrderAsync(long currentUserId, long orderId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store == null)
            return BaseResponse<OrderReviewDto?>.Fail("Store not found");

        var items = await MapAsync(_unitOfWork.GetRepository<OrderReview>().Query()
            .Where(x => x.OrderId == orderId && x.StoreRefCode == store.RefCode));

        return BaseResponse<OrderReviewDto?>.Success(items.FirstOrDefault());
    }

    private async Task<BaseResponse<OrderReviewDto>> CreateAsync(Order? order, CreateOrderReviewRequestDto request)
    {
        if (order is null)
            return BaseResponse<OrderReviewDto>.Fail("Không tìm thấy đơn hàng");

        if (order.OrderStatus != OrderStatus.Paid)
            return BaseResponse<OrderReviewDto>.Fail("Chỉ đánh giá được đơn hàng đã thanh toán");

        if (request.Rating < 1 || request.Rating > 5)
            return BaseResponse<OrderReviewDto>.Fail("Vui lòng chọn số sao từ 1 đến 5");

        var reasons = request.Reasons
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().Replace(Separator, ' '))
            .Distinct()
            .ToList();
        var comment = request.Comment?.Trim();

        if (reasons.Count == 0 && string.IsNullOrWhiteSpace(comment))
            return BaseResponse<OrderReviewDto>.Fail("Vui lòng chọn hoặc nhập lý do đánh giá");

        if (comment?.Length > 500)
            return BaseResponse<OrderReviewDto>.Fail("Nội dung đánh giá tối đa 500 ký tự");

        if (string.Join(Separator, reasons).Length > 500)
            return BaseResponse<OrderReviewDto>.Fail("Lý do đánh giá quá dài");

        if (request.Images.Count > MaxImages)
            return BaseResponse<OrderReviewDto>.Fail($"Chỉ được tải tối đa {MaxImages} ảnh");

        if (request.Images.Any(x => x.Length == 0 || x.Length > MaxImageBytes || !(x.ContentType?.StartsWith("image/") ?? false)))
            return BaseResponse<OrderReviewDto>.Fail("Ảnh phải là file hình, mỗi ảnh tối đa 5MB");

        var repoReview = _unitOfWork.GetRepository<OrderReview>();

        if (await repoReview.Query().AnyAsync(x => x.OrderId == order.Id))
            return BaseResponse<OrderReviewDto>.Fail("Đơn hàng này đã được đánh giá");

        var publicIds = new List<string>();
        foreach (var image in request.Images)
            publicIds.Add(await _cloudinaryService.UploadReviewImageAsync(image));

        var review = new OrderReview
        {
            OrderId = order.Id,
            StoreRefCode = order.StoreRefCode,
            CustomerAccountId = order.CustomerAccountId,
            CustomerId = order.CustomerAccountId == null ? order.CustomerId : null,
            Rating = (short)request.Rating,
            Reasons = reasons.Count > 0 ? string.Join(Separator, reasons) : null,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment,
            ImagePublicIds = publicIds.Count > 0 ? string.Join(Separator, publicIds) : null,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = order.CustomerAccountId
        };

        await repoReview.AddAsync(review);
        await _unitOfWork.SaveChangesAsync();

        var points = await _loyaltyService.AwardReviewAsync(review, publicIds.Count > 0);
        _customerOrderEmailService.QueueReview(review.Id, points);
        var items = await MapAsync(repoReview.Query().Where(x => x.Id == review.Id));

        return BaseResponse<OrderReviewDto>.Success(items.First(),
            points > 0 ? $"Cảm ơn bạn đã đánh giá, bạn được cộng {points:N0} điểm" : "Cảm ơn bạn đã đánh giá");
    }

    private async Task<long?> GuestCustomerIdAsync(string? deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return null;

        var customer = await _unitOfWork.GetRepository<Customer>()
            .FirstOrDefaultAsync(x => x.DeviceId == deviceId && x.LinkedAccountId == null);

        return customer?.Id;
    }

    private async Task<List<OrderReviewDto>> MapAsync(IQueryable<OrderReview> query)
    {
        var rows = await query.AsNoTracking()
            .Join(_unitOfWork.GetRepository<Order>().Query(), review => review.OrderId, order => order.Id, (review, order) => new
            {
                Review = review,
                order.OrderCode,
                ProfileName = _unitOfWork.GetRepository<AccountProfile>().Query()
                    .Where(p => p.AccountId == review.CustomerAccountId)
                    .Select(p => p.FullName)
                    .FirstOrDefault(),
                GuestName = _unitOfWork.GetRepository<Customer>().Query()
                    .Where(c => c.Id == review.CustomerId)
                    .Select(c => c.CustomerName)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return rows.Select(x => new OrderReviewDto
        {
            Id = x.Review.Id,
            OrderId = x.Review.OrderId,
            OrderCode = x.OrderCode,
            CustomerName = x.ProfileName ?? x.GuestName ?? "Khách",
            Rating = x.Review.Rating,
            Reasons = string.IsNullOrWhiteSpace(x.Review.Reasons) ? new List<string>() : x.Review.Reasons.Split(Separator).ToList(),
            Comment = x.Review.Comment,
            ImageUrls = string.IsNullOrWhiteSpace(x.Review.ImagePublicIds)
                ? new List<string>()
                : x.Review.ImagePublicIds.Split(Separator).Select(_cloudinaryService.BuildImageUrl).ToList(),
            CreatedAt = x.Review.CreatedAt
        }).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToList();
    }
}
