using FoodEmolite.Application.DTOs.Loyalty;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Services;

public class LoyaltyService : ILoyaltyService
{
    public const string FreeItem = "FREE_ITEM";
    public const string BuyXGetY = "BUY_X_GET_Y";
    public const string Discount = "DISCOUNT";
    private const string Available = "AVAILABLE";
    private const string Used = "USED";
    private const string TypeOrder = "ORDER";
    private const string TypeReview = "REVIEW";
    private const string TypeRedeem = "REDEEM";
    private const int DefaultPoints = 10;
    private const int MaxSettingPoints = 10000;
    private const int MaxRewards = 20;
    private static readonly string[] RewardTypes = { FreeItem, BuyXGetY, Discount };

    private readonly IUnitOfWork _unitOfWork;

    public LoyaltyService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<BaseResponse<LoyaltySettingDto>> GetSettingAsync(long currentUserId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<LoyaltySettingDto>.Fail("Store not found");

        var setting = await GetSettingEntityAsync(store.RefCode!);

        return BaseResponse<LoyaltySettingDto>.Success(ToSettingDto(setting));
    }

    public async Task<BaseResponse<LoyaltySettingDto>> UpdateSettingAsync(long currentUserId, LoyaltySettingDto request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<LoyaltySettingDto>.Fail("Store not found");

        if (new[] { request.OrderPoints, request.ReviewPoints, request.ReviewImagePoints }.Any(x => x < 0 || x > MaxSettingPoints))
            return BaseResponse<LoyaltySettingDto>.Fail($"Số điểm cộng phải từ 0 đến {MaxSettingPoints:N0}");

        var repo = _unitOfWork.GetRepository<LoyaltySetting>();
        var setting = await repo.FirstOrDefaultAsync(x => x.StoreRefCode == store.RefCode);
        var now = DateTimeHelper.VnNow;

        if (setting is null)
        {
            setting = new LoyaltySetting { StoreRefCode = store.RefCode!, CreatedAt = now, CreatedBy = currentUserId };
            await repo.AddAsync(setting);
        }
        else
        {
            setting.UpdatedAt = now;
            setting.UpdatedBy = currentUserId;
        }

        setting.IsEnabled = request.IsEnabled;
        setting.OrderPoints = request.OrderPoints;
        setting.ReviewPoints = request.ReviewPoints;
        setting.ReviewImagePoints = request.ReviewImagePoints;

        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<LoyaltySettingDto>.Success(ToSettingDto(setting), "Đã lưu cài đặt tích điểm");
    }

    public async Task<BaseResponse<List<LoyaltyRewardDto>>> GetRewardsAsync(long currentUserId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<List<LoyaltyRewardDto>>.Fail("Store not found");

        return BaseResponse<List<LoyaltyRewardDto>>.Success(await LoadRewardsAsync(store.RefCode!, false));
    }

    public async Task<BaseResponse<LoyaltyRewardDto>> SaveRewardAsync(long currentUserId, long? id, SaveLoyaltyRewardRequestDto request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<LoyaltyRewardDto>.Fail("Store not found");

        var name = request.Name?.Trim() ?? string.Empty;
        var foodIds = request.StoreFoodIds.Distinct().ToList();

        if (name.Length == 0 || name.Length > 100)
            return BaseResponse<LoyaltyRewardDto>.Fail("Tên quà bắt buộc và tối đa 100 ký tự");

        if (!RewardTypes.Contains(request.RewardType))
            return BaseResponse<LoyaltyRewardDto>.Fail("Loại quà không hợp lệ");

        if (request.PointsCost <= 0 || request.PointsCost > 1_000_000)
            return BaseResponse<LoyaltyRewardDto>.Fail("Số điểm cần đổi phải từ 1 đến 1.000.000");

        if (request.RewardType == Discount && (request.DiscountAmount is not > 0 || request.DiscountAmount > 10_000_000))
            return BaseResponse<LoyaltyRewardDto>.Fail("Số tiền giảm phải lớn hơn 0 và tối đa 10.000.000đ");

        if (request.RewardType == FreeItem && request.MaxItemPrice is <= 0)
            return BaseResponse<LoyaltyRewardDto>.Fail("Giá trị món tặng tối đa phải lớn hơn 0");

        if (request.RewardType == BuyXGetY
            && (request.BuyQuantity is not (>= 1 and <= 99) || request.GetQuantity is not (>= 1 and <= 99)))
            return BaseResponse<LoyaltyRewardDto>.Fail("Số lượng mua và tặng phải từ 1 đến 99");

        if (foodIds.Count > 0)
        {
            var validCount = await _unitOfWork.GetRepository<StoreFood>().Query()
                .CountAsync(x => foodIds.Contains(x.Id) && x.StoreRefCode == store.RefCode && !x.IsDeleted && !x.IsPayLater && x.Price > 0);

            if (validCount != foodIds.Count)
                return BaseResponse<LoyaltyRewardDto>.Fail("Có món không hợp lệ (món trả sau hoặc 0đ không áp dụng được)");
        }

        var repo = _unitOfWork.GetRepository<LoyaltyReward>();
        var now = DateTimeHelper.VnNow;
        LoyaltyReward? reward;

        if (id is null)
        {
            if (await repo.Query().CountAsync(x => x.StoreRefCode == store.RefCode && !x.IsDeleted) >= MaxRewards)
                return BaseResponse<LoyaltyRewardDto>.Fail($"Mỗi cửa hàng tối đa {MaxRewards} quà đổi điểm");

            reward = new LoyaltyReward { StoreRefCode = store.RefCode!, CreatedAt = now, CreatedBy = currentUserId };
            await repo.AddAsync(reward);
        }
        else
        {
            reward = await repo.FirstOrDefaultAsync(x => x.Id == id && x.StoreRefCode == store.RefCode && !x.IsDeleted);

            if (reward is null)
                return BaseResponse<LoyaltyRewardDto>.Fail("Không tìm thấy quà");

            reward.UpdatedAt = now;
            reward.UpdatedBy = currentUserId;
        }

        reward.Name = name;
        reward.RewardType = request.RewardType;
        reward.PointsCost = request.PointsCost;
        reward.DiscountAmount = request.RewardType == Discount ? request.DiscountAmount : null;
        reward.MaxItemPrice = request.RewardType == FreeItem ? request.MaxItemPrice : null;
        reward.BuyQuantity = request.RewardType == BuyXGetY ? request.BuyQuantity : null;
        reward.GetQuantity = request.RewardType == BuyXGetY ? request.GetQuantity : null;
        reward.StoreFoodIds = request.RewardType != Discount && foodIds.Count > 0 ? string.Join(',', foodIds) : null;
        reward.IsActive = request.IsActive;

        await _unitOfWork.SaveChangesAsync();

        var saved = (await LoadRewardsAsync(store.RefCode!, false)).First(x => x.Id == reward.Id);

        return BaseResponse<LoyaltyRewardDto>.Success(saved, "Đã lưu quà đổi điểm");
    }

    public async Task<BaseResponse<string>> DeleteRewardAsync(long currentUserId, long id)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var reward = await _unitOfWork.GetRepository<LoyaltyReward>()
            .FirstOrDefaultAsync(x => x.Id == id && x.StoreRefCode == store.RefCode && !x.IsDeleted);

        if (reward is null)
            return BaseResponse<string>.Fail("Không tìm thấy quà");

        reward.IsDeleted = true;
        reward.IsActive = false;
        reward.UpdatedAt = DateTimeHelper.VnNow;
        reward.UpdatedBy = currentUserId;

        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<string>.Success("Đã xoá quà, voucher khách đã đổi vẫn dùng được");
    }

    public async Task<BaseResponse<CustomerLoyaltyDto>> GetCustomerLoyaltyAsync(long? accountId, string? deviceId, string storeRefCode)
    {
        var setting = await GetSettingEntityAsync(storeRefCode);
        var result = new CustomerLoyaltyDto
        {
            IsEnabled = setting.IsEnabled,
            OrderPoints = setting.OrderPoints,
            ReviewPoints = setting.ReviewPoints,
            ReviewImagePoints = setting.ReviewImagePoints,
            Rewards = setting.IsEnabled ? await LoadRewardsAsync(storeRefCode, true) : new List<LoyaltyRewardDto>()
        };

        var (customerAccountId, customerId) = await ResolveCustomerAsync(accountId, deviceId);

        if (customerAccountId == null && customerId == null)
            return BaseResponse<CustomerLoyaltyDto>.Success(result);

        var transactions = OwnedTransactions(storeRefCode, customerAccountId, customerId);

        result.Points = await transactions.SumAsync(x => x.Points);
        result.Transactions = await transactions.AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(30)
            .Select(x => new LoyaltyTransactionDto { Id = x.Id, Points = x.Points, Type = x.Type, Note = x.Note, CreatedAt = x.CreatedAt })
            .ToListAsync();

        var vouchers = await OwnedVouchers(storeRefCode, customerAccountId, customerId)
            .AsNoTracking()
            .Where(x => x.Status == Available)
            .OrderBy(x => x.Id)
            .ToListAsync();

        var foodNames = await LoadFoodNamesAsync(vouchers.SelectMany(x => ParseIds(x.StoreFoodIds)));

        result.Vouchers = vouchers.Select(x =>
        {
            var ids = ParseIds(x.StoreFoodIds);
            return new LoyaltyVoucherDto
            {
                Id = x.Id,
                Name = x.Name,
                RewardType = x.RewardType,
                PointsCost = x.PointsCost,
                DiscountAmount = x.DiscountAmount,
                MaxItemPrice = x.MaxItemPrice,
                BuyQuantity = x.BuyQuantity,
                GetQuantity = x.GetQuantity,
                StoreFoodIds = ids,
                StoreFoodNames = ids.Where(foodNames.ContainsKey).Select(id => foodNames[id]).ToList(),
                CreatedAt = x.CreatedAt
            };
        }).ToList();

        return BaseResponse<CustomerLoyaltyDto>.Success(result);
    }

    public async Task<BaseResponse<string>> RedeemAsync(long? accountId, RedeemLoyaltyRewardRequestDto request)
    {
        var setting = await GetSettingEntityAsync(request.StoreRefCode);

        if (!setting.IsEnabled)
            return BaseResponse<string>.Fail("Cửa hàng chưa bật tích điểm");

        var (customerAccountId, customerId) = await ResolveCustomerAsync(accountId, request.DeviceId);

        if (customerAccountId == null && customerId == null)
            return BaseResponse<string>.Fail("Bạn chưa có điểm tại cửa hàng này");

        var reward = await _unitOfWork.GetRepository<LoyaltyReward>().Query().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.RewardId && x.StoreRefCode == request.StoreRefCode && x.IsActive && !x.IsDeleted);

        if (reward is null)
            return BaseResponse<string>.Fail("Quà không còn áp dụng");

        if (customerAccountId != null)
            await _unitOfWork.GetRepository<Account>().Query().Where(x => x.Id == customerAccountId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, x => x.UpdatedAt));
        else
            await _unitOfWork.GetRepository<Customer>().Query().Where(x => x.Id == customerId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, x => x.UpdatedAt));

        var points = await OwnedTransactions(request.StoreRefCode, customerAccountId, customerId)
            .SumAsync(x => x.Points);

        if (points < reward.PointsCost)
            return BaseResponse<string>.Fail($"Bạn cần {reward.PointsCost:N0} điểm, hiện có {points:N0} điểm");

        var now = DateTimeHelper.VnNow;
        var voucher = new LoyaltyVoucher
        {
            StoreRefCode = reward.StoreRefCode,
            RewardId = reward.Id,
            CustomerAccountId = customerAccountId,
            CustomerId = customerId,
            Name = reward.Name,
            RewardType = reward.RewardType,
            PointsCost = reward.PointsCost,
            DiscountAmount = reward.DiscountAmount,
            MaxItemPrice = reward.MaxItemPrice,
            BuyQuantity = reward.BuyQuantity,
            GetQuantity = reward.GetQuantity,
            StoreFoodIds = reward.StoreFoodIds,
            Status = Available,
            CreatedAt = now,
            CreatedBy = customerAccountId
        };

        await _unitOfWork.GetRepository<LoyaltyVoucher>().AddAsync(voucher);
        await _unitOfWork.SaveChangesAsync();

        await _unitOfWork.GetRepository<LoyaltyTransaction>().AddAsync(new LoyaltyTransaction
        {
            StoreRefCode = reward.StoreRefCode,
            CustomerAccountId = customerAccountId,
            CustomerId = customerId,
            Points = -reward.PointsCost,
            Type = TypeRedeem,
            VoucherId = voucher.Id,
            Note = $"Đổi quà: {reward.Name}",
            CreatedAt = now,
            CreatedBy = customerAccountId
        });
        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<string>.Success($"Đã đổi \"{reward.Name}\", voucher sẽ dùng được khi đặt món");
    }

    public async Task<(LoyaltyVoucher? Voucher, decimal Discount, string? Error)> ClaimVoucherAsync(
        long? voucherId, string storeRefCode, long? customerAccountId, long? customerId, List<LoyaltyCartLine> lines, decimal totalAmount)
    {
        if (voucherId is null)
            return (null, 0, null);

        if (customerAccountId == null && customerId == null)
            return (null, 0, "Không tìm thấy voucher");

        var claimed = await OwnedVouchers(storeRefCode, customerAccountId, customerId)
            .Where(x => x.Id == voucherId && x.Status == Available)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, DateTimeHelper.VnNow));

        if (claimed == 0)
            return (null, 0, "Voucher không tồn tại hoặc đã được dùng");

        var voucher = await _unitOfWork.GetRepository<LoyaltyVoucher>().Query().FirstAsync(x => x.Id == voucherId);
        var discount = ComputeDiscount(voucher, lines, totalAmount);

        return discount <= 0
            ? (null, 0, $"Giỏ hàng chưa đủ điều kiện dùng voucher \"{voucher.Name}\"")
            : (voucher, discount, null);
    }

    public async Task UseVoucherAsync(LoyaltyVoucher voucher, long orderId)
    {
        voucher.Status = Used;
        voucher.UsedOrderId = orderId;
        voucher.UsedAt = DateTimeHelper.VnNow;
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task SyncOrderAsync(Order order)
    {
        var now = DateTimeHelper.VnNow;
        var cancelled = order.OrderStatus == OrderStatus.Cancelled || order.OrderStatus == OrderStatus.Refunded;

        if (cancelled && order.LoyaltyVoucherId != null)
            await _unitOfWork.GetRepository<LoyaltyVoucher>().Query()
                .Where(x => x.Id == order.LoyaltyVoucherId && x.UsedOrderId == order.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, Available)
                    .SetProperty(x => x.UsedOrderId, (long?)null)
                    .SetProperty(x => x.UsedAt, (DateTime?)null)
                    .SetProperty(x => x.UpdatedAt, now));

        if (order.OrderSource == OrderSource.Pos || (order.CustomerAccountId == null && order.CustomerId == null))
            return;

        var customerId = order.CustomerAccountId == null ? order.CustomerId : null;
        var repo = _unitOfWork.GetRepository<LoyaltyTransaction>();
        var earned = await repo.Query()
            .Where(x => x.OrderId == order.Id && x.Type == TypeOrder)
            .SumAsync(x => x.Points);

        int change;
        string note;

        if (order.OrderStatus == OrderStatus.Paid)
        {
            if (earned > 0)
                return;

            var setting = await GetSettingEntityAsync(order.StoreRefCode!);

            if (!setting.IsEnabled || setting.OrderPoints <= 0)
                return;

            change = setting.OrderPoints;
            note = $"Đơn #{order.OrderCode} đã thanh toán";
        }
        else
        {
            if (earned <= 0)
                return;

            change = -earned;
            note = cancelled ? $"Đơn #{order.OrderCode} bị huỷ" : $"Đơn #{order.OrderCode} chuyển về chưa thanh toán";
        }

        await repo.AddAsync(new LoyaltyTransaction
        {
            StoreRefCode = order.StoreRefCode!,
            CustomerAccountId = order.CustomerAccountId,
            CustomerId = customerId,
            Points = change,
            Type = TypeOrder,
            OrderId = order.Id,
            Note = note,
            CreatedAt = now
        });
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<int> AwardReviewAsync(OrderReview review, bool hasImage)
    {
        var setting = await GetSettingEntityAsync(review.StoreRefCode);

        if (!setting.IsEnabled)
            return 0;

        var points = setting.ReviewPoints + (hasImage ? setting.ReviewImagePoints : 0);

        if (points <= 0)
            return 0;

        await _unitOfWork.GetRepository<LoyaltyTransaction>().AddAsync(new LoyaltyTransaction
        {
            StoreRefCode = review.StoreRefCode,
            CustomerAccountId = review.CustomerAccountId,
            CustomerId = review.CustomerId,
            Points = points,
            Type = TypeReview,
            OrderId = review.OrderId,
            Note = hasImage ? "Đánh giá đơn hàng kèm ảnh" : "Đánh giá đơn hàng",
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = review.CustomerAccountId
        });
        await _unitOfWork.SaveChangesAsync();

        return points;
    }

    public static decimal ComputeDiscount(LoyaltyVoucher voucher, List<LoyaltyCartLine> lines, decimal totalAmount)
    {
        var foodIds = ParseIds(voucher.StoreFoodIds);
        var eligible = lines
            .Where(x => x.Quantity > 0 && x.LineTotal > 0 && (foodIds.Count == 0 || foodIds.Contains(x.StoreFoodId)))
            .GroupBy(x => x.StoreFoodId)
            .Select(g => new { Quantity = g.Sum(x => x.Quantity), UnitPrice = g.Min(x => x.LineTotal / x.Quantity) })
            .ToList();

        var discount = voucher.RewardType switch
        {
            Discount => voucher.DiscountAmount ?? 0,
            FreeItem => eligible.Select(x => voucher.MaxItemPrice is > 0 ? Math.Min(x.UnitPrice, voucher.MaxItemPrice.Value) : x.UnitPrice)
                .DefaultIfEmpty(0).Max(),
            BuyXGetY => eligible
                .Where(x => x.Quantity >= (voucher.BuyQuantity ?? 1) + (voucher.GetQuantity ?? 1))
                .Select(x => x.UnitPrice * (voucher.GetQuantity ?? 1))
                .DefaultIfEmpty(0).Max(),
            _ => 0
        };

        return Math.Min(Math.Round(discount, 0), totalAmount);
    }

    private async Task<(long? CustomerAccountId, long? CustomerId)> ResolveCustomerAsync(long? accountId, string? deviceId)
    {
        if (accountId != null)
            return (accountId, null);

        if (string.IsNullOrWhiteSpace(deviceId))
            return (null, null);

        var customerId = await _unitOfWork.GetRepository<Customer>().Query()
            .Where(x => x.DeviceId == deviceId && x.LinkedAccountId == null)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync();

        return (null, customerId);
    }

    private IQueryable<LoyaltyTransaction> OwnedTransactions(string storeRefCode, long? customerAccountId, long? customerId)
        => _unitOfWork.GetRepository<LoyaltyTransaction>().Query().Where(x => x.StoreRefCode == storeRefCode
            && (customerAccountId != null ? x.CustomerAccountId == customerAccountId : x.CustomerAccountId == null && x.CustomerId == customerId));

    private IQueryable<LoyaltyVoucher> OwnedVouchers(string storeRefCode, long? customerAccountId, long? customerId)
        => _unitOfWork.GetRepository<LoyaltyVoucher>().Query().Where(x => x.StoreRefCode == storeRefCode
            && (customerAccountId != null ? x.CustomerAccountId == customerAccountId : x.CustomerAccountId == null && x.CustomerId == customerId));

    private async Task<LoyaltySetting> GetSettingEntityAsync(string storeRefCode)
        => await _unitOfWork.GetRepository<LoyaltySetting>().Query().AsNoTracking()
               .FirstOrDefaultAsync(x => x.StoreRefCode == storeRefCode)
           ?? new LoyaltySetting
           {
               StoreRefCode = storeRefCode,
               OrderPoints = DefaultPoints,
               ReviewPoints = DefaultPoints,
               ReviewImagePoints = DefaultPoints
           };

    private async Task<List<LoyaltyRewardDto>> LoadRewardsAsync(string storeRefCode, bool activeOnly)
    {
        var rewards = await _unitOfWork.GetRepository<LoyaltyReward>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == storeRefCode && !x.IsDeleted && (!activeOnly || x.IsActive))
            .OrderBy(x => x.PointsCost).ThenBy(x => x.Id)
            .ToListAsync();

        var foodNames = await LoadFoodNamesAsync(rewards.SelectMany(x => ParseIds(x.StoreFoodIds)));

        return rewards.Select(x =>
        {
            var ids = ParseIds(x.StoreFoodIds);
            return new LoyaltyRewardDto
            {
                Id = x.Id,
                Name = x.Name,
                RewardType = x.RewardType,
                PointsCost = x.PointsCost,
                DiscountAmount = x.DiscountAmount,
                MaxItemPrice = x.MaxItemPrice,
                BuyQuantity = x.BuyQuantity,
                GetQuantity = x.GetQuantity,
                StoreFoodIds = ids,
                StoreFoodNames = ids.Where(foodNames.ContainsKey).Select(id => foodNames[id]).ToList(),
                IsActive = x.IsActive
            };
        }).ToList();
    }

    private async Task<Dictionary<long, string>> LoadFoodNamesAsync(IEnumerable<long> ids)
    {
        var list = ids.Distinct().ToList();

        if (list.Count == 0)
            return new Dictionary<long, string>();

        return await _unitOfWork.GetRepository<StoreFood>().Query().AsNoTracking()
            .Where(x => list.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.FoodName);
    }

    private static List<long> ParseIds(string? value)
        => string.IsNullOrWhiteSpace(value)
            ? new List<long>()
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).ToList();

    private static LoyaltySettingDto ToSettingDto(LoyaltySetting setting) => new()
    {
        IsEnabled = setting.IsEnabled,
        OrderPoints = setting.OrderPoints,
        ReviewPoints = setting.ReviewPoints,
        ReviewImagePoints = setting.ReviewImagePoints
    };
}
