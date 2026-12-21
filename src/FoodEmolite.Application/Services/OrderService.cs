using FoodEmolite.Application.Permissions;
using FoodEmolite.Application.DTOs.Email;
using FoodEmolite.Application.DTOs.Loyalty;
using FoodEmolite.Application.DTOs.Notification;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Shared.Common;
using FoodEmolite.Application.DTOs.Order;
using FoodEmolite.Application.DTOs.Promotion;
using FoodEmolite.Application.DTOs.Realtime;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Services;

public class OrderService : IOrderService
{
    private static readonly string[] AllowedPaymentMethods = { "CASH", "BANK_TRANSFER", "WALLET" };

    private const string OrderChangedMessage = "Đơn hàng vừa được cập nhật, vui lòng tải lại trang";

    private readonly IUnitOfWork _unitOfWork;
    private static readonly HttpClient _httpClient = new HttpClient();
    private readonly IRealtimeNotificationService _realtimeNotificationService;
    private readonly IPromotionService _promotionService;
    private readonly IActivityLogService _activityLogService;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly IStoreNotificationService _storeNotificationService;
    private readonly IInventoryService _inventoryService;
    private readonly IOrderLinkService _orderLinkService;
    private readonly IWalletService _walletService;
    private readonly IStoreFinanceService _storeFinanceService;
    private readonly ICustomerNotificationService _customerNotificationService;
    private readonly ILoyaltyService _loyaltyService;
    private readonly ICustomerOrderEmailService _customerOrderEmailService;

    public OrderService(
        IUnitOfWork unitOfWork,
        IRealtimeNotificationService realtimeNotificationService,
        IPromotionService promotionService,
        IActivityLogService activityLogService,
        ICloudinaryService cloudinaryService,
        IStoreNotificationService storeNotificationService,
        IInventoryService inventoryService,
        IOrderLinkService orderLinkService,
        IWalletService walletService,
        IStoreFinanceService storeFinanceService,
        ICustomerNotificationService customerNotificationService,
        ILoyaltyService loyaltyService,
        ICustomerOrderEmailService customerOrderEmailService)
    {
        _loyaltyService = loyaltyService;
        _customerOrderEmailService = customerOrderEmailService;
        _customerNotificationService = customerNotificationService;
        _walletService = walletService;
        _storeFinanceService = storeFinanceService;
        _unitOfWork = unitOfWork;
        _realtimeNotificationService = realtimeNotificationService;
        _promotionService = promotionService;
        _activityLogService = activityLogService;
        _cloudinaryService = cloudinaryService;
        _storeNotificationService = storeNotificationService;
        _inventoryService = inventoryService;
        _orderLinkService = orderLinkService;
    }

    private string? BuildFoodThumbnailUrl(string? thumbnailRefCode) => !string.IsNullOrWhiteSpace(thumbnailRefCode) ? _cloudinaryService.BuildImageUrl(thumbnailRefCode) : null;

    public async Task<BaseResponse<CreateOrderResponseDto>> CreateAsync(long currentUserId, string refCode, CreateOrderRequestDto request)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoOrderItemOption = _unitOfWork.GetRepository<OrderItemOption>();
        var repoOrderHistory = _unitOfWork.GetRepository<OrderHistory>();

        if (request.Items == null || !request.Items.Any())
            return BaseResponse<CreateOrderResponseDto>.Fail("Sản phẩm trong đơn bắt buộc tồn tại");

        if (request.Items.Any(x => x.Quantity <= 0))
            return BaseResponse<CreateOrderResponseDto>.Fail("Quantity must be greater than 0");

        if (!AllowedPaymentMethods.Contains(request.PaymentMethod))
            return BaseResponse<CreateOrderResponseDto>.Fail("Invalid PaymentMethod");

        // Token còn hạn nhưng tài khoản đã bị khoá hoặc xoá (VD: nhân viên đã nghỉ) thì không đặt được đơn.
        if (!await _unitOfWork.GetRepository<Account>().AnyAsync(x => x.Id == currentUserId && x.IsActive && !x.IsDeleted))
            return BaseResponse<CreateOrderResponseDto>.Fail("Tài khoản không tồn tại hoặc đã bị khoá");

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.RefCode == request.StoreRefCode &&
            x.IsActive &&
            !x.IsDeleted);

        if (store is null)
            return BaseResponse<CreateOrderResponseDto>.Fail("Store not found");

        var (orderLinkId, orderLinkError) = await _orderLinkService.ValidateForOrderAsync(request.OrderLinkCode, store.RefCode!);

        if (orderLinkError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(orderLinkError);

        // Chủ cửa hàng hoặc nhân viên có quyền bán tại quầy (POS): đơn đứng tên chủ cửa hàng, người tạo là người đang bán.
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);
        var isCounterSale = access?.Store.Id == store.Id && access.HasAny(Permission.PosSell);
        var customerAccountId = isCounterSale ? store.OwnerAccountId ?? currentUserId : currentUserId;

        // Cửa hàng tạo ở POS = đơn tại quầy; user đăng nhập đặt = đơn giao hàng, bắt buộc có địa chỉ.
        DeliveryAddress? deliveryAddress = null;

        if (!isCounterSale)
        {
            var (address, addressError) = ResolveDeliveryAddress(request);

            if (addressError != null)
                return BaseResponse<CreateOrderResponseDto>.Fail(addressError);

            deliveryAddress = address;
        }

        var storeFoodIds = request.Items
            .Select(x => x.StoreFoodId)
            .Distinct()
            .ToList();

        await LockFoodsAsync(storeFoodIds);

        var foods = await repoFood
            .Query()
            .Where(x =>
                storeFoodIds.Contains(x.Id) &&
                x.StoreRefCode == request.StoreRefCode &&
                x.IsAvailable &&
                !x.IsDeleted)
            .ToListAsync();

        if (foods.Count != storeFoodIds.Count)
            return BaseResponse<CreateOrderResponseDto>.Fail("Food not found");

        var isPayLater = foods.Any(x => x.IsPayLater);

        if (!isPayLater && !IsPaymentMethodAllowed(store, request.PaymentMethod))
            return BaseResponse<CreateOrderResponseDto>.Fail("Cửa hàng không hỗ trợ phương thức thanh toán này");

        var requiredQuantities = request.Items.GroupBy(x => x.StoreFoodId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        foreach (var food in foods)
        {
            var requiredQty = requiredQuantities[food.Id];

            if (food.Quantity < requiredQty)
                return BaseResponse<CreateOrderResponseDto>.Fail($"Món \"{food.FoodName}\" không đủ số lượng");
        }

        var (promotionContext, promoCodeError) = await LoadPromotionContextAsync(request.StoreRefCode, request.PromoCode);

        if (promotionContext is null)
            return BaseResponse<CreateOrderResponseDto>.Fail(promoCodeError ?? "Không tải được thông tin khuyến mãi");

        var (storeWideDiscountOverrides, storeWideDiscountError) = await ValidateSelectedStoreWideDiscountsAsync(
            promotionContext, request.SelectedStoreWideDiscounts, foods, customerAccountId, null, bypassCustomerLimit: isCounterSale);

        if (storeWideDiscountError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(storeWideDiscountError);

        promotionContext.StoreWideDiscountOverrides = storeWideDiscountOverrides;

        var totalQuantity = request.Items.Sum(x => x.Quantity);

        var originalSubtotal = request.Items.Sum(item =>
        {
            var food = foods.First(x => x.Id == item.StoreFoodId);
            var optionAmount = item.Options?.Sum(x => x.AdditionalPrice) ?? 0;

            return (food.Price + optionAmount) * item.Quantity;
        });

        decimal totalAmount = 0;
        var loyaltyLines = new List<LoyaltyCartLine>();

        foreach (var item in request.Items)
        {
            var food = foods.First(x => x.Id == item.StoreFoodId);
            var optionAmount = item.Options?.Sum(x => x.AdditionalPrice) ?? 0;
            var lineTotal = ComputeLineTotal(food, item.Quantity, optionAmount, promotionContext, originalSubtotal, totalQuantity);

            totalAmount += lineTotal;
            loyaltyLines.Add(new LoyaltyCartLine(food.Id, item.Quantity, lineTotal));
        }

        var (selectedGifts, giftError) = ValidateSelectedGifts(promotionContext, request.SelectedGifts, totalAmount, totalQuantity);

        if (giftError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(giftError);

        var giftFoodIds = selectedGifts.Select(x => x.StoreFoodId).Distinct().ToList();

        await LockFoodsAsync(giftFoodIds);

        var giftFoods = await repoFood
            .Query()
            .Where(x => giftFoodIds.Contains(x.Id) && x.StoreRefCode == request.StoreRefCode && x.IsAvailable && !x.IsDeleted)
            .ToListAsync();

        if (giftFoods.Count != giftFoodIds.Count)
            return BaseResponse<CreateOrderResponseDto>.Fail("Có món quà tặng không khả dụng");

        foreach (var gift in selectedGifts)
        {
            var giftFood = giftFoods.First(x => x.Id == gift.StoreFoodId);

            if (giftFood.Quantity < gift.Quantity)
                return BaseResponse<CreateOrderResponseDto>.Fail($"Món quà tặng \"{giftFood.FoodName}\" không đủ số lượng");
        }

        var (loyaltyVoucher, loyaltyDiscount, loyaltyError) = await _loyaltyService.ClaimVoucherAsync(
            request.LoyaltyVoucherId, store.RefCode!, customerAccountId, null, loyaltyLines, totalAmount);

        if (loyaltyError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(loyaltyError);

        totalAmount -= loyaltyDiscount;

        var payByWallet = !isPayLater && request.PaymentMethod == "WALLET";

        if (payByWallet && isCounterSale)
            return BaseResponse<CreateOrderResponseDto>.Fail("Đơn tại quầy không hỗ trợ thanh toán bằng ví");

        var (walletTransactionId, walletError) = payByWallet
            ? await DebitWalletForOrderAsync(currentUserId, null, totalAmount)
            : (null, null);

        if (walletError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(walletError);

        foreach (var food in foods)
        {
            food.Quantity -= requiredQuantities[food.Id];
            repoFood.Update(food);
        }

        foreach (var gift in selectedGifts)
        {
            var giftFood = giftFoods.First(x => x.Id == gift.StoreFoodId);
            giftFood.Quantity -= gift.Quantity;
            repoFood.Update(giftFood);
        }

        await _unitOfWork.SaveChangesAsync();

        var order = new Order
        {
            OrderCode = GenerateOrderCode(),
            RefCode = refCode,
            CustomerAccountId = customerAccountId,
            StoreRefCode = request.StoreRefCode,
            OrderLinkId = orderLinkId,
            TotalAmount = totalAmount,
            LoyaltyVoucherId = loyaltyVoucher?.Id,
            LoyaltyDiscount = loyaltyDiscount,
            OrderStatus = (totalAmount <= 0 && !isPayLater) || payByWallet ? OrderStatus.Paid : OrderStatus.Unpaid,
            PaymentMethod = isPayLater ? "CASH" : request.PaymentMethod,
            Note = request.Note,
            OrderSource = isCounterSale ? OrderSource.Pos : OrderSource.WebUser,
            OrderType = OrderType.DineIn,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        };

        deliveryAddress?.ApplyTo(order);

        await repoOrder.AddAsync(order);
        await _unitOfWork.SaveChangesAsync();
        await AttachWalletTransactionAsync(walletTransactionId, order);

        if (loyaltyVoucher != null)
            await _loyaltyService.UseVoucherAsync(loyaltyVoucher, order.Id);

        foreach (var item in request.Items)
        {
            var food = foods.First(x => x.Id == item.StoreFoodId);

            await AddOrderItemsForLineAsync(
                repoOrderItem, repoOrderItemOption, refCode, order.Id, food, item.Quantity, item.Options, promotionContext, currentUserId,
                originalSubtotal, totalQuantity, item.Note);
        }

        foreach (var gift in selectedGifts)
        {
            var giftFood = giftFoods.First(x => x.Id == gift.StoreFoodId);

            await repoOrderItem.AddAsync(new OrderItem
            {
                RefCode = refCode,
                OrderId = order.Id,
                StoreFoodId = giftFood.Id,
                Quantity = gift.Quantity,
                UnitPrice = 0,
                CostPrice = giftFood.CostPrice,
                TotalPrice = 0,
                CreatedAt = DateTimeHelper.VnNow,
                CreatedBy = currentUserId
            });

            await _unitOfWork.SaveChangesAsync();
        }

        await TrackOrderSaleAsync(order, foods.Concat(giftFoods), requiredQuantities, selectedGifts);

        await repoOrderHistory.AddAsync(new OrderHistory
        {
            RefCode = refCode,
            OrderId = order.Id,
            OldStatus = null,
            NewStatus = order.OrderStatus,
            ChangedNote = order.Note,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        });

        await _unitOfWork.SaveChangesAsync();

        await BroadcastFoodQuantitiesAsync(request.StoreRefCode, foods.Concat(giftFoods));
        await _loyaltyService.SyncOrderAsync(order);

        await SavePromotionRedemptionsAsync(request.SelectedStoreWideDiscounts, promotionContext, order.Id, customerAccountId, null);

        var actorDisplayName = await GetCustomerDisplayNameAsync(currentUserId);

        await BroadcastNewOrderAsync(order, actorDisplayName);

        if (isCounterSale)
        {
            await _activityLogService.LogAsync(
                "Agent",
                currentUserId,
                actorDisplayName,
                "CREATE_ORDER",
                $"{(access!.IsOwner ? "Chủ cửa hàng" : "Nhân viên")} tạo đơn hàng \"{order.OrderCode}\" tại quầy (POS), tổng tiền {order.TotalAmount:N0}đ",
                store.RefCode, targetType: "ORDER", targetId: order.Id);
        }
        else
        {
            await _activityLogService.LogAsync(
                "Customer",
                currentUserId,
                actorDisplayName,
                "CREATE_ORDER",
                $"Tạo đơn hàng \"{order.OrderCode}\" tại cửa hàng \"{store.StoreName}\", tổng tiền {order.TotalAmount:N0}đ", storeRefCode: store.RefCode, targetType: "ORDER", targetId: order.Id);
        }

        return BaseResponse<CreateOrderResponseDto>.Success(
            new CreateOrderResponseDto
            {
                OrderId = order.Id,
                OrderCode = order.OrderCode,
                OrderStatus = order.OrderStatus,
                PaymentMethod = order.PaymentMethod,
                TotalAmount = order.TotalAmount
            });
    }

    public async Task<BaseResponse<CreateOrderResponseDto>> CreateGuestAsync(CreateGuestOrderRequestDto request)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoOrderItemOption = _unitOfWork.GetRepository<OrderItemOption>();
        var repoOrderHistory = _unitOfWork.GetRepository<OrderHistory>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        if (string.IsNullOrWhiteSpace(request.CustomerName))
            return BaseResponse<CreateOrderResponseDto>.Fail("Customer name is required");

        if (request.Items == null || !request.Items.Any())
            return BaseResponse<CreateOrderResponseDto>.Fail("Order item is required");

        if (request.Items.Any(x => x.Quantity <= 0))
            return BaseResponse<CreateOrderResponseDto>.Fail("Quantity must be greater than 0");

        if (!AllowedPaymentMethods.Contains(request.PaymentMethod))
            return BaseResponse<CreateOrderResponseDto>.Fail("Phương thức thanh toán không hợp lệ");

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.RefCode == request.StoreRefCode &&
            x.IsActive &&
            !x.IsDeleted);

        if (store is null)
            return BaseResponse<CreateOrderResponseDto>.Fail("Store not found");

        var (orderLinkId, orderLinkError) = await _orderLinkService.ValidateForOrderAsync(request.OrderLinkCode, store.RefCode!);

        if (orderLinkError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(orderLinkError);

        // Khách vãng lai luôn là đơn giao hàng — bắt buộc có địa chỉ.
        var (deliveryAddress, addressError) = ResolveDeliveryAddress(request);

        if (addressError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(addressError);

        var storeFoodIds = request.Items
            .Select(x => x.StoreFoodId)
            .Distinct()
            .ToList();

        await LockFoodsAsync(storeFoodIds);

        var foods = await repoFood
            .Query()
            .Where(x =>
                storeFoodIds.Contains(x.Id) &&
                x.StoreRefCode == request.StoreRefCode &&
                x.IsAvailable &&
                !x.IsDeleted)
            .ToListAsync();

        if (foods.Count != storeFoodIds.Count)
            return BaseResponse<CreateOrderResponseDto>.Fail("Food not found");

        var isPayLater = foods.Any(x => x.IsPayLater);

        if (!isPayLater && !IsPaymentMethodAllowed(store, request.PaymentMethod))
            return BaseResponse<CreateOrderResponseDto>.Fail("Cửa hàng không hỗ trợ phương thức thanh toán này");

        var requiredQuantities = request.Items.GroupBy(x => x.StoreFoodId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        foreach (var food in foods)
        {
            var requiredQty = requiredQuantities[food.Id];

            if (food.Quantity < requiredQty)
                return BaseResponse<CreateOrderResponseDto>.Fail($"Món \"{food.FoodName}\" không đủ số lượng");
        }

        // Lấy trước Customer (nếu có) theo deviceId để dùng kiểm tra đã dùng khuyến mãi
        // "áp dụng toàn bộ sản phẩm" (ApplyToAllProducts) hay chưa — khách vãng lai mới (customer =
        // null) coi như chưa từng dùng, sẽ được tạo record Customer bên dưới sau khi đơn được duyệt.
        Customer customer = null;

        if (!string.IsNullOrWhiteSpace(request.DeviceId))
        {
            customer = await repoCustomer.FirstOrDefaultAsync(x => x.DeviceId == request.DeviceId && x.LinkedAccountId == null);
        }

        var (promotionContext, promoCodeError) = await LoadPromotionContextAsync(request.StoreRefCode, request.PromoCode);

        if (promotionContext is null)
            return BaseResponse<CreateOrderResponseDto>.Fail(promoCodeError ?? "Không tải được thông tin khuyến mãi");

        var (storeWideDiscountOverrides, storeWideDiscountError) = await ValidateSelectedStoreWideDiscountsAsync(
            promotionContext, request.SelectedStoreWideDiscounts, foods, null, customer?.Id);

        if (storeWideDiscountError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(storeWideDiscountError);

        promotionContext.StoreWideDiscountOverrides = storeWideDiscountOverrides;

        // Tính trước trên giá GỐC (chưa khuyến mãi) để xét điều kiện "mua tối thiểu" của từng CT —
        // tránh vòng lặp phụ thuộc (giá phụ thuộc điều kiện, điều kiện lại phụ thuộc giá đã giảm).
        var totalQuantity = request.Items.Sum(x => x.Quantity);

        var originalSubtotal = request.Items.Sum(item =>
        {
            var food = foods.First(x => x.Id == item.StoreFoodId);
            var optionAmount = item.Options?.Sum(x => x.AdditionalPrice) ?? 0;

            return (food.Price + optionAmount) * item.Quantity;
        });

        decimal totalAmount = 0;
        var loyaltyLines = new List<LoyaltyCartLine>();

        foreach (var item in request.Items)
        {
            var food = foods.First(x => x.Id == item.StoreFoodId);
            var optionAmount = item.Options?.Sum(x => x.AdditionalPrice) ?? 0;
            var lineTotal = ComputeLineTotal(food, item.Quantity, optionAmount, promotionContext, originalSubtotal, totalQuantity);

            totalAmount += lineTotal;
            loyaltyLines.Add(new LoyaltyCartLine(food.Id, item.Quantity, lineTotal));
        }

        var (selectedGifts, giftError) = ValidateSelectedGifts(promotionContext, request.SelectedGifts, totalAmount, totalQuantity);

        if (giftError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(giftError);

        var giftFoodIds = selectedGifts.Select(x => x.StoreFoodId).Distinct().ToList();

        await LockFoodsAsync(giftFoodIds);

        var giftFoods = await repoFood
            .Query()
            .Where(x => giftFoodIds.Contains(x.Id) && x.StoreRefCode == request.StoreRefCode && x.IsAvailable && !x.IsDeleted)
            .ToListAsync();

        if (giftFoods.Count != giftFoodIds.Count)
            return BaseResponse<CreateOrderResponseDto>.Fail("Có món quà tặng không khả dụng");

        foreach (var gift in selectedGifts)
        {
            var giftFood = giftFoods.First(x => x.Id == gift.StoreFoodId);

            if (giftFood.Quantity < gift.Quantity)
                return BaseResponse<CreateOrderResponseDto>.Fail($"Món quà tặng \"{giftFood.FoodName}\" không đủ số lượng");
        }

        if (customer != null)
        {
            var lockedCustomer = await repoCustomer.Query()
                .Where(x => x.Id == customer.Id && x.LinkedAccountId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, DateTimeHelper.VnNow));

            if (lockedCustomer == 0)
                return BaseResponse<CreateOrderResponseDto>.Fail("Dữ liệu khách vừa được đồng bộ sang tài khoản, vui lòng tải lại trang");
        }

        var (loyaltyVoucher, loyaltyDiscount, loyaltyError) = await _loyaltyService.ClaimVoucherAsync(
            request.LoyaltyVoucherId, store.RefCode!, null, customer?.Id, loyaltyLines, totalAmount);

        if (loyaltyError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(loyaltyError);

        totalAmount -= loyaltyDiscount;

        var payByWallet = !isPayLater && request.PaymentMethod == "WALLET";

        var (walletTransactionId, walletError) = payByWallet
            ? await DebitWalletForOrderAsync(null, customer?.Id, totalAmount)
            : (null, null);

        if (walletError != null)
            return BaseResponse<CreateOrderResponseDto>.Fail(walletError);

        foreach (var food in foods)
        {
            food.Quantity -= requiredQuantities[food.Id];
            repoFood.Update(food);
        }

        foreach (var gift in selectedGifts)
        {
            var giftFood = giftFoods.First(x => x.Id == gift.StoreFoodId);
            giftFood.Quantity -= gift.Quantity;
            repoFood.Update(giftFood);
        }

        await _unitOfWork.SaveChangesAsync();

        if (customer is null)
        {
            customer = new Customer
            {
                RefCode = Guid.NewGuid().ToString().ToUpper(),
                CustomerCode = GenerateCustomerCode(),
                CustomerName = request.CustomerName.Trim(),
                DeviceId = request.DeviceId,
                CreatedAt = DateTimeHelper.VnNow
            };

            await repoCustomer.AddAsync(customer);
            await _unitOfWork.SaveChangesAsync();
        }
        else
        {
            customer.CustomerName = request.CustomerName.Trim();
            await _unitOfWork.SaveChangesAsync();
        }

        var refCode = customer.RefCode;

        var order = new Order
        {
            OrderCode = GenerateOrderCode(),
            RefCode = refCode,
            CustomerAccountId = null,
            CustomerId = customer.Id,
            StoreRefCode = request.StoreRefCode,
            OrderLinkId = orderLinkId,
            TotalAmount = totalAmount,
            LoyaltyVoucherId = loyaltyVoucher?.Id,
            LoyaltyDiscount = loyaltyDiscount,
            OrderStatus = (totalAmount <= 0 && !isPayLater) || payByWallet ? OrderStatus.Paid : OrderStatus.Unpaid,
            PaymentMethod = isPayLater ? "CASH" : request.PaymentMethod,
            Note = request.Note,
            OrderSource = OrderSource.WebGuest,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = null
        };

        deliveryAddress!.ApplyTo(order);

        await repoOrder.AddAsync(order);
        await _unitOfWork.SaveChangesAsync();
        await AttachWalletTransactionAsync(walletTransactionId, order);

        if (loyaltyVoucher != null)
            await _loyaltyService.UseVoucherAsync(loyaltyVoucher, order.Id);

        foreach (var item in request.Items)
        {
            var food = foods.First(x => x.Id == item.StoreFoodId);

            await AddOrderItemsForLineAsync(
                repoOrderItem, repoOrderItemOption, refCode, order.Id, food, item.Quantity, item.Options, promotionContext, null,
                originalSubtotal, totalQuantity, item.Note);
        }

        foreach (var gift in selectedGifts)
        {
            var giftFood = giftFoods.First(x => x.Id == gift.StoreFoodId);

            await repoOrderItem.AddAsync(new OrderItem
            {
                RefCode = refCode,
                OrderId = order.Id,
                StoreFoodId = giftFood.Id,
                Quantity = gift.Quantity,
                UnitPrice = 0,
                CostPrice = giftFood.CostPrice,
                TotalPrice = 0,
                CreatedAt = DateTimeHelper.VnNow,
                CreatedBy = null
            });

            await _unitOfWork.SaveChangesAsync();
        }

        await TrackOrderSaleAsync(order, foods.Concat(giftFoods), requiredQuantities, selectedGifts);

        await repoOrderHistory.AddAsync(new OrderHistory
        {
            RefCode = refCode,
            OrderId = order.Id,
            OldStatus = null,
            NewStatus = order.OrderStatus,
            ChangedNote = order.Note,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = null
        });

        await _unitOfWork.SaveChangesAsync();

        await BroadcastFoodQuantitiesAsync(request.StoreRefCode, foods.Concat(giftFoods));
        await _loyaltyService.SyncOrderAsync(order);

        await SavePromotionRedemptionsAsync(request.SelectedStoreWideDiscounts, promotionContext, order.Id, null, customer.Id);

        await BroadcastNewOrderAsync(order, customer.CustomerName);

        await _activityLogService.LogAsync(
            "Guest",
            customer.Id,
            customer.CustomerName,
            "CREATE_ORDER",
            $"Khách vãng lai tạo đơn hàng \"{order.OrderCode}\" tại cửa hàng \"{store.StoreName}\", tổng tiền {order.TotalAmount:N0}đ", storeRefCode: store.RefCode, targetType: "ORDER", targetId: order.Id);

        return BaseResponse<CreateOrderResponseDto>.Success(
            new CreateOrderResponseDto
            {
                OrderId = order.Id,
                OrderCode = order.OrderCode,
                OrderStatus = order.OrderStatus,
                PaymentMethod = order.PaymentMethod,
                TotalAmount = order.TotalAmount
            });
    }

    public async Task<BaseTableResponse<OrderResponseDto>> GetMyOrdersAsync(long currentUserId, int page, int pageSize)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();
        var repoAccount = _unitOfWork.GetRepository<Account>();
        var repoAccountProfile = _unitOfWork.GetRepository<AccountProfile>();

        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 10 : pageSize;

        var query = repoOrder
            .Query()
            .AsNoTracking()
            .Where(x => x.CustomerAccountId == currentUserId);

        var totalRecords = await query.CountAsync();

        var items = await (
             from order in query

             join account in repoAccount.Query().AsNoTracking()
                 on order.CustomerAccountId equals account.Id

             join profile in repoAccountProfile.Query().AsNoTracking()
                 on account.Id equals profile.AccountId into profileGroup

             from profile in profileGroup.DefaultIfEmpty()

             orderby order.Id descending

             select new OrderResponseDto
             {
                 Id = order.Id,
                 OrderCode = order.OrderCode,
                 RefCode = order.RefCode,
                 CustomerAccountId = order.CustomerAccountId,

                 CustomerName =
                     profile != null && !string.IsNullOrEmpty(profile.FullName)
                         ? profile.FullName
                         : account.Username,

                 StoreRefCode = order.StoreRefCode,
                 TotalAmount = order.TotalAmount,
                 OrderStatus = order.OrderStatus,
                 PaymentMethod = order.PaymentMethod,
                 Note = order.Note,
                 CancelReason = order.CancelReason,
                 LoyaltyDiscount = order.LoyaltyDiscount,
                 CreatedAt = order.CreatedAt,
                 OrderSource = order.OrderSource,
                 OrderType = order.OrderType,
                 DeliveryPhone = order.DeliveryPhone,
                 DeliveryProvinceCode = order.DeliveryProvinceCode,
                 DeliveryProvinceName = order.DeliveryProvinceName,
                 DeliveryWardCode = order.DeliveryWardCode,
                 DeliveryWardName = order.DeliveryWardName,
                 DeliveryStreet = order.DeliveryStreet,
                 DeliveryLatitude = order.DeliveryLatitude,
                 DeliveryLongitude = order.DeliveryLongitude,
                 Items = new List<OrderItemResponseDto>()
             })
             .Skip((page - 1) * pageSize)
             .Take(pageSize)
             .ToListAsync();

        var orderIds = items
            .Select(x => x.Id)
            .ToList();

        var orderItems = await (
            from orderItem in repoOrderItem.Query().AsNoTracking()
            join food in repoFood.Query().AsNoTracking()
                on orderItem.StoreFoodId equals food.Id
            where orderIds.Contains(orderItem.OrderId)
            select new OrderItemResponseDto
            {
                Id = orderItem.Id,
                OrderId = orderItem.OrderId,
                StoreFoodId = orderItem.StoreFoodId,
                FoodName = food.FoodName,
                ProductCode = food.ProductCode,
                ThumbnailUrl = food.ThumbnailUrl,
                Quantity = orderItem.Quantity,
                UnitPrice = orderItem.UnitPrice,
                TotalPrice = orderItem.TotalPrice,
                OriginalUnitPrice = orderItem.OriginalUnitPrice,
                PromotionId = orderItem.PromotionId,
                PromotionName = orderItem.PromotionName,
                Note = orderItem.Note
            })
            .ToListAsync();
        await FillOrderItemOptionsAsync(orderItems);

        foreach (var item in orderItems)
        {
            item.ThumbnailUrl = BuildFoodThumbnailUrl(item.ThumbnailUrl);
        }
        foreach (var order in items)
        {
            order.Items = orderItems
                .Where(x => x.OrderId == order.Id)
                .ToList();
        }

        return new BaseTableResponse<OrderResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords
        };
    }

    public async Task<BaseResponse<OrderResponseDto>> GetDetailAsync(long id, long currentUserId)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();

        var order = await repoOrder.FirstOrDefaultAsync(x =>
            x.Id == id &&
            x.CustomerAccountId == currentUserId);

        if (order is null)
            return BaseResponse<OrderResponseDto>.Fail("Order not found");

        var items = await (
            from orderItem in repoOrderItem.Query().AsNoTracking()
            join food in repoFood.Query().AsNoTracking()
                on orderItem.StoreFoodId equals food.Id
            where orderItem.OrderId == order.Id
            select new OrderItemResponseDto
            {
                Id = orderItem.Id,
                OrderId = orderItem.OrderId,
                StoreFoodId = orderItem.StoreFoodId,
                FoodName = food.FoodName,
                ProductCode = food.ProductCode,
                ThumbnailUrl = food.ThumbnailUrl,
                Quantity = orderItem.Quantity,
                UnitPrice = orderItem.UnitPrice,
                TotalPrice = orderItem.TotalPrice,
                OriginalUnitPrice = orderItem.OriginalUnitPrice,
                PromotionId = orderItem.PromotionId,
                PromotionName = orderItem.PromotionName,
                Note = orderItem.Note
            })
            .ToListAsync();
        await FillOrderItemOptionsAsync(items);

        foreach (var item in items)
        {
            item.ThumbnailUrl = BuildFoodThumbnailUrl(item.ThumbnailUrl);
        }
        return BaseResponse<OrderResponseDto>.Success(new OrderResponseDto
        {
            Id = order.Id,
            OrderCode = order.OrderCode,
            RefCode = order.RefCode,
            CustomerAccountId = order.CustomerAccountId,
            StoreRefCode = order.StoreRefCode,
            TotalAmount = order.TotalAmount,
            OrderStatus = order.OrderStatus,
            PaymentMethod = order.PaymentMethod,
            Note = order.Note,
            CancelReason = order.CancelReason,
            LoyaltyDiscount = order.LoyaltyDiscount,
            CreatedAt = order.CreatedAt,
            OrderSource = order.OrderSource,
            OrderType = order.OrderType,
            DeliveryPhone = order.DeliveryPhone,
            DeliveryProvinceCode = order.DeliveryProvinceCode,
            DeliveryProvinceName = order.DeliveryProvinceName,
            DeliveryWardCode = order.DeliveryWardCode,
            DeliveryWardName = order.DeliveryWardName,
            DeliveryStreet = order.DeliveryStreet,
            DeliveryLatitude = order.DeliveryLatitude,
            DeliveryLongitude = order.DeliveryLongitude,
            Items = items
        });
    }

    public async Task<BaseResponse<OrderResponseDto>> GetDetailByStoreAsync(long id, long currentUserId)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();
        var repoAccount = _unitOfWork.GetRepository<Account>();
        var repoAccountProfile = _unitOfWork.GetRepository<AccountProfile>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<OrderResponseDto>.Fail("Store not found");

        var order = await repoOrder.FirstOrDefaultAsync(x =>
            x.Id == id &&
            x.StoreRefCode == store.RefCode);

        if (order is null)
            return BaseResponse<OrderResponseDto>.Fail("Order not found");

        var account = order.CustomerAccountId != null
            ? await repoAccount.FirstOrDefaultAsync(x => x.Id == order.CustomerAccountId)
            : null;

        var profile = account != null
            ? await repoAccountProfile.FirstOrDefaultAsync(x => x.AccountId == account.Id)
            : null;

        var customer = account is null && order.CustomerId != null
            ? await repoCustomer.FirstOrDefaultAsync(x => x.Id == order.CustomerId)
            : null;

        var customerName = account != null
            ? (!string.IsNullOrEmpty(profile?.FullName) ? profile!.FullName : account.Username)
            : (customer?.CustomerName ?? "Khách vãng lai");

        var items = await (
            from orderItem in repoOrderItem.Query().AsNoTracking()
            join food in repoFood.Query().AsNoTracking()
                on orderItem.StoreFoodId equals food.Id
            where orderItem.OrderId == order.Id
            select new OrderItemResponseDto
            {
                Id = orderItem.Id,
                OrderId = orderItem.OrderId,
                StoreFoodId = orderItem.StoreFoodId,
                FoodName = food.FoodName,
                ProductCode = food.ProductCode,
                ThumbnailUrl = food.ThumbnailUrl,
                Quantity = orderItem.Quantity,
                UnitPrice = orderItem.UnitPrice,
                TotalPrice = orderItem.TotalPrice,
                OriginalUnitPrice = orderItem.OriginalUnitPrice,
                PromotionId = orderItem.PromotionId,
                PromotionName = orderItem.PromotionName,
                Note = orderItem.Note,
                IsPayLater = food.IsPayLater
            })
            .ToListAsync();
        await FillOrderItemOptionsAsync(items);

        foreach (var item in items)
        {
            item.ThumbnailUrl = BuildFoodThumbnailUrl(item.ThumbnailUrl);
        }

        return BaseResponse<OrderResponseDto>.Success(new OrderResponseDto
        {
            Id = order.Id,
            OrderCode = order.OrderCode,
            RefCode = order.RefCode,
            CustomerAccountId = order.CustomerAccountId,
            CustomerName = customerName,
            StoreRefCode = order.StoreRefCode,
            TotalAmount = order.TotalAmount,
            OrderStatus = order.OrderStatus,
            PaymentMethod = order.PaymentMethod,
            Note = order.Note,
            CancelReason = order.CancelReason,
            LoyaltyDiscount = order.LoyaltyDiscount,
            CreatedAt = order.CreatedAt,
            OrderSource = order.OrderSource,
            OrderType = order.OrderType,
            DeliveryPhone = order.DeliveryPhone,
            DeliveryProvinceCode = order.DeliveryProvinceCode,
            DeliveryProvinceName = order.DeliveryProvinceName,
            DeliveryWardCode = order.DeliveryWardCode,
            DeliveryWardName = order.DeliveryWardName,
            DeliveryStreet = order.DeliveryStreet,
            DeliveryLatitude = order.DeliveryLatitude,
            DeliveryLongitude = order.DeliveryLongitude,
            Items = items
        });
    }

    private static IQueryable<Order> ApplyStatusFilter(IQueryable<Order> query, string? status)
    {
        return EnumCode.TryParse<OrderStatus>(status, out var orderStatus)
            ? query.Where(x => x.OrderStatus == orderStatus)
            : query;
    }

    private static IQueryable<Order> ApplyPromotionFilter(
        IQueryable<Order> query,
        string? promotionType,
        string? promotionKeyword,
        IQueryable<OrderItem> orderItems,
        IQueryable<Promotion> promotions)
    {
        if (promotionType == "NONE")
        {
            query = query.Where(o => !orderItems.Any(i => i.OrderId == o.Id && i.PromotionId != null));
        }
        else if (!string.IsNullOrWhiteSpace(promotionType))
        {
            query = query.Where(o => orderItems.Any(i =>
                i.OrderId == o.Id &&
                promotions.Any(p => p.Id == i.PromotionId && p.PromotionType == promotionType)));
        }

        if (!string.IsNullOrWhiteSpace(promotionKeyword))
        {
            var keyword = promotionKeyword.Trim().ToLower();

            query = query.Where(o => orderItems.Any(i =>
                i.OrderId == o.Id &&
                i.PromotionId != null &&
                (
                    (i.PromotionName != null && i.PromotionName.ToLower().Contains(keyword)) ||
                    promotions.Any(p =>
                        p.Id == i.PromotionId &&
                        p.PromotionCode != null &&
                        p.PromotionCode.ToLower().Contains(keyword))
                )));
        }

        return query;
    }

    public async Task<BaseTableResponse<OrderResponseDto>> GetByStoreRefCodeAsync(long currentUserId, BaseSearchRequest<OrderSearchRequest> request)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();
        var repoAccount = _unitOfWork.GetRepository<Account>();
        var repoAccountProfile = _unitOfWork.GetRepository<AccountProfile>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        request.Page = request.Page <= 0 ? 1 : request.Page;
        request.PageSize = request.PageSize <= 0 ? 10 : request.PageSize;

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return new BaseTableResponse<OrderResponseDto> { Items = [], Page = request.Page, PageSize = request.PageSize, TotalRecords = 0 };

        var search = request.SearchParams;

        var query = repoOrder
            .Query()
            .AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode);

        if (!string.IsNullOrWhiteSpace(search?.CustomerRefCode))
        {
            if (search.IsGuestCustomer)
            {
                var guestIds = repoCustomer.Query().Where(c => c.RefCode == search.CustomerRefCode).Select(c => (long?)c.Id);
                query = query.Where(x => x.CustomerAccountId == null && guestIds.Contains(x.CustomerId));
            }
            else
            {
                var accountIds = repoAccount.Query().Where(a => a.RefCode == search.CustomerRefCode).Select(a => (long?)a.Id);
                query = query.Where(x => accountIds.Contains(x.CustomerAccountId));
            }
        }

        query = ApplyStatusFilter(query, search?.Status);

        if (search?.ExcludeCancelled == true && string.IsNullOrWhiteSpace(search.Status))
        {
            query = query.Where(x => x.OrderStatus != OrderStatus.Cancelled && x.OrderStatus != OrderStatus.Refunded);
        }

        if (search?.OrderSource != null)
        {
            query = query.Where(x => x.OrderSource == search.OrderSource);
        }

        if (search?.FromDate != null)
        {
            var fromDate = search.FromDate.Value.Date;
            query = query.Where(x => x.CreatedAt >= fromDate);
        }

        if (search?.ToDate != null)
        {
            var toDate = search.ToDate.Value.Date.AddDays(1);
            query = query.Where(x => x.CreatedAt < toDate);
        }

        query = ApplyPromotionFilter(
            query,
            search?.PromotionType,
            search?.PromotionKeyword,
            repoOrderItem.Query().AsNoTracking(),
            _unitOfWork.GetRepository<Promotion>().Query().AsNoTracking());

        var projectedQuery =
            from order in query

            join account in repoAccount.Query().AsNoTracking()
                on order.CustomerAccountId equals account.Id into accountGroup
            from account in accountGroup.DefaultIfEmpty()

            join profile in repoAccountProfile.Query().AsNoTracking()
                on account.Id equals profile.AccountId into profileGroup
            from profile in profileGroup.DefaultIfEmpty()

            join customer in repoCustomer.Query().AsNoTracking()
                on order.CustomerId equals customer.Id into customerGroup
            from customer in customerGroup.DefaultIfEmpty()

            select new OrderResponseDto
            {
                Id = order.Id,
                OrderCode = order.OrderCode,
                RefCode = order.RefCode,

                CustomerAccountId = order.CustomerAccountId,

                CustomerName =
                    account != null
                        ? (
                            profile != null && !string.IsNullOrEmpty(profile.FullName)
                                ? profile.FullName
                                : account.Username
                        )
                        : (
                            customer != null
                                ? customer.CustomerName
                                : "Khách vãng lai"
                        ),

                StoreRefCode = order.StoreRefCode,
                TotalAmount = order.TotalAmount,
                OrderStatus = order.OrderStatus,
                PaymentMethod = order.PaymentMethod,
                Note = order.Note,
                CancelReason = order.CancelReason,
                LoyaltyDiscount = order.LoyaltyDiscount,
                CreatedAt = order.CreatedAt,
                OrderSource = order.OrderSource,
                OrderType = order.OrderType,
                DeliveryPhone = order.DeliveryPhone,
                DeliveryProvinceCode = order.DeliveryProvinceCode,
                DeliveryProvinceName = order.DeliveryProvinceName,
                DeliveryWardCode = order.DeliveryWardCode,
                DeliveryWardName = order.DeliveryWardName,
                DeliveryStreet = order.DeliveryStreet,
                DeliveryLatitude = order.DeliveryLatitude,
                DeliveryLongitude = order.DeliveryLongitude,
                Items = new List<OrderItemResponseDto>()
            };

        if (!string.IsNullOrWhiteSpace(search?.Keyword))
        {
            var keyword = search.Keyword.Trim().ToLower();

            projectedQuery = projectedQuery.Where(x =>
                x.OrderCode.ToLower().Contains(keyword) ||
                x.RefCode.ToLower().Contains(keyword) ||
                x.CustomerName.ToLower().Contains(keyword) ||
                (x.Note != null && x.Note.ToLower().Contains(keyword)) ||
                (x.DeliveryPhone != null && x.DeliveryPhone.Contains(keyword)) ||
                (x.DeliveryStreet != null && x.DeliveryStreet.ToLower().Contains(keyword))
            );
        }
        var totalRecords = await projectedQuery.CountAsync();
        projectedQuery = request.SortBy switch
        {
            "totalAmount" => request.Asc
                ? projectedQuery.OrderBy(x => x.TotalAmount)
                : projectedQuery.OrderByDescending(x => x.TotalAmount),

            "createdAt" => request.Asc
                ? projectedQuery.OrderBy(x => x.CreatedAt)
                : projectedQuery.OrderByDescending(x => x.CreatedAt),

            "orderCode" => request.Asc
                ? projectedQuery.OrderBy(x => x.OrderCode)
                : projectedQuery.OrderByDescending(x => x.OrderCode),

            _ => projectedQuery.OrderByDescending(x => x.Id)
        };

        var items = await projectedQuery
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        var orderIds = items
            .Select(x => x.Id)
            .ToList();

        var orderItems = await (
            from orderItem in repoOrderItem.Query().AsNoTracking()
            join food in repoFood.Query().AsNoTracking()
                on orderItem.StoreFoodId equals food.Id
            where orderIds.Contains(orderItem.OrderId)
            select new OrderItemResponseDto
            {
                Id = orderItem.Id,
                OrderId = orderItem.OrderId,
                StoreFoodId = orderItem.StoreFoodId,
                FoodName = food.FoodName,
                ProductCode = food.ProductCode,
                ThumbnailUrl = food.ThumbnailUrl,
                Quantity = orderItem.Quantity,
                UnitPrice = orderItem.UnitPrice,
                TotalPrice = orderItem.TotalPrice,
                OriginalUnitPrice = orderItem.OriginalUnitPrice,
                PromotionId = orderItem.PromotionId,
                PromotionName = orderItem.PromotionName,
                Note = orderItem.Note
            })
            .ToListAsync();

        await FillOrderItemOptionsAsync(orderItems);

        foreach (var item in orderItems)
        {
            item.ThumbnailUrl = BuildFoodThumbnailUrl(item.ThumbnailUrl);
        }

        foreach (var order in items)
        {
            order.Items = orderItems
                .Where(x => x.OrderId == order.Id)
                .ToList();
        }

        return new BaseTableResponse<OrderResponseDto>
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalRecords = totalRecords
        };
    }

    public async Task<BaseResponse<string>> UpdatePaymentStatusAsync(long id, long currentUserId, string refCode, UpdatePaymentStatusRequestDto request)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderHistory = _unitOfWork.GetRepository<OrderHistory>();

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var order = await repoOrder.FirstOrDefaultAsync(x => x.Id == id && x.StoreRefCode == store.RefCode);

        if (order is null)
            return BaseResponse<string>.Fail("Order not found");

        if (request.NewStatus != OrderStatus.Unpaid && request.NewStatus != OrderStatus.Paid)
            return BaseResponse<string>.Fail("Invalid payment status");

        if (order.OrderStatus == OrderStatus.Cancelled || order.OrderStatus == OrderStatus.Refunded)
            return BaseResponse<string>.Fail("Cannot update payment status of a cancelled order");

        if (order.OrderStatus == request.NewStatus)
            return BaseResponse<string>.Fail("Payment status is already updated");

        if (order.PaymentMethod == "WALLET" && request.NewStatus == OrderStatus.Unpaid)
            return BaseResponse<string>.Fail("Đơn trả bằng ví không thể chuyển về chưa thanh toán");

        if (!await LockOrderAsync(order))
            return BaseResponse<string>.Fail(OrderChangedMessage);

        var oldStatus = order.OrderStatus;

        order.OrderStatus = request.NewStatus;
        order.UpdatedAt = DateTimeHelper.VnNow;
        order.UpdatedBy = currentUserId;

        repoOrder.Update(order);

        await repoOrderHistory.AddAsync(new OrderHistory
        {
            RefCode = refCode,
            OrderId = order.Id,
            OldStatus = oldStatus,
            NewStatus = request.NewStatus,
            ChangedNote = request.ChangedNote,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        });

        await _unitOfWork.SaveChangesAsync();

        await NotifyCustomerOrderChangedAsync(order);
        await _loyaltyService.SyncOrderAsync(order);

        if (request.NewStatus == OrderStatus.Paid)
        {
            _customerOrderEmailService.QueueOrder(order.Id, CustomerOrderEmailKind.Paid);

            var confirmerName = await GetCustomerDisplayNameAsync(currentUserId);

            await _activityLogService.LogAsync(
                "Agent",
                currentUserId,
                confirmerName,
                "CONFIRM_PAYMENT",
                $"Xác nhận thanh toán đơn hàng \"{order.OrderCode}\", tổng tiền {order.TotalAmount:N0}đ",
                order.StoreRefCode, targetType: "ORDER", targetId: order.Id);

            await _storeFinanceService.ResolveCustomerOwesAsync(order, currentUserId);
        }

        return BaseResponse<string>.Success("Update payment status successfully");
    }

    public async Task<BaseResponse<string>> ConfirmBankTransferAsync(long orderId, decimal amount)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var order = await repoOrder.FirstOrDefaultAsync(x => x.Id == orderId && !x.IsDelete);

        if (order is null)
            return BaseResponse<string>.Fail("Không tìm thấy đơn");

        if (order.OrderStatus == OrderStatus.Cancelled || order.OrderStatus == OrderStatus.Refunded)
            return BaseResponse<string>.Fail("Đơn đã huỷ");

        if (order.OrderStatus != OrderStatus.Unpaid)
            return BaseResponse<string>.Fail("Đơn đã thanh toán trước đó");

        if (order.PaymentMethod != "BANK_TRANSFER")
            return BaseResponse<string>.Fail("Đơn không thanh toán chuyển khoản");

        if (Math.Round(order.TotalAmount, 0) != amount)
            return BaseResponse<string>.Fail($"Sai số tiền, đơn cần {order.TotalAmount:N0}đ");

        if (!await LockOrderAsync(order))
            return BaseResponse<string>.Fail(OrderChangedMessage);

        const string note = "Tự xác nhận từ biến động số dư ngân hàng";

        order.OrderStatus = OrderStatus.Paid;
        order.UpdatedAt = DateTimeHelper.VnNow;
        repoOrder.Update(order);

        await _unitOfWork.GetRepository<OrderHistory>().AddAsync(new OrderHistory
        {
            RefCode = order.RefCode,
            OrderId = order.Id,
            OldStatus = OrderStatus.Unpaid,
            NewStatus = OrderStatus.Paid,
            ChangedNote = note,
            CreatedAt = DateTimeHelper.VnNow
        });

        await _unitOfWork.SaveChangesAsync();
        await NotifyCustomerOrderChangedAsync(order);
        await _loyaltyService.SyncOrderAsync(order);
        _customerOrderEmailService.QueueOrder(order.Id, CustomerOrderEmailKind.Paid);

        await _realtimeNotificationService.SendToStoreGroupAsync(order.StoreRefCode!, "OrderPaid", new OrderStatusChangedDto
        {
            OrderId = order.Id,
            OrderCode = order.OrderCode,
            OrderStatus = order.OrderStatus,
            TotalAmount = order.TotalAmount
        });

        await _activityLogService.LogAsync("System", null, "Hệ thống", "CONFIRM_PAYMENT",
            $"{note} cho đơn hàng \"{order.OrderCode}\", tổng tiền {order.TotalAmount:N0}đ",
            order.StoreRefCode, targetType: "ORDER", targetId: order.Id);

        await _storeFinanceService.ResolveCustomerOwesAsync(order, null);

        return BaseResponse<string>.Success("OK");
    }

    public async Task<BaseResponse<string>> UpdatePayLaterPriceAsync(long id, long currentUserId, UpdatePayLaterPriceRequestDto request)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var order = await repoOrder.FirstOrDefaultAsync(x => x.Id == id && x.StoreRefCode == store.RefCode && !x.IsDelete);

        if (order is null)
            return BaseResponse<string>.Fail("Order not found");

        if (order.OrderStatus == OrderStatus.Cancelled || order.OrderStatus == OrderStatus.Refunded)
            return BaseResponse<string>.Fail("Đơn đã huỷ, không thể cập nhật giá");

        if (order.OrderStatus == OrderStatus.Paid)
            return BaseResponse<string>.Fail("Đơn đã thanh toán, không thể cập nhật giá");

        if (!await LockOrderAsync(order))
            return BaseResponse<string>.Fail(OrderChangedMessage);

        var orderItems = await repoOrderItem.Query()
            .Where(x => x.OrderId == order.Id)
            .ToListAsync();

        var storeFoodIds = orderItems.Select(x => x.StoreFoodId).Distinct().ToList();

        var payLaterFoodIds = await repoFood.Query()
            .Where(x => storeFoodIds.Contains(x.Id) && x.IsPayLater)
            .Select(x => x.Id)
            .ToListAsync();

        foreach (var itemRequest in request.Items)
        {
            var orderItem = orderItems.FirstOrDefault(x => x.Id == itemRequest.OrderItemId);

            if (orderItem is null)
                return BaseResponse<string>.Fail("Món không thuộc đơn hàng");

            if (!payLaterFoodIds.Contains(orderItem.StoreFoodId))
                return BaseResponse<string>.Fail("Chỉ được cập nhật giá cho món trả tiền sau");

            orderItem.UnitPrice = itemRequest.UnitPrice;
            orderItem.OriginalUnitPrice = itemRequest.UnitPrice;
            orderItem.TotalPrice = itemRequest.UnitPrice * orderItem.Quantity;
            orderItem.UpdatedAt = DateTimeHelper.VnNow;
            orderItem.UpdatedBy = currentUserId;

            repoOrderItem.Update(orderItem);
        }

        var oldTotal = order.TotalAmount;

        order.TotalAmount = Math.Max(0, orderItems.Sum(x => x.TotalPrice) - order.LoyaltyDiscount);
        order.UpdatedAt = DateTimeHelper.VnNow;
        order.UpdatedBy = currentUserId;

        repoOrder.Update(order);

        await _unitOfWork.SaveChangesAsync();
        await NotifyCustomerOrderChangedAsync(order);
        await _loyaltyService.SyncOrderAsync(order);

        var actorDisplayName = await GetCustomerDisplayNameAsync(currentUserId);

        await _activityLogService.LogAsync(
            "Agent",
            currentUserId,
            actorDisplayName,
            "UPDATE_PAY_LATER_PRICE",
            $"Cập nhật giá món trả tiền sau cho đơn \"{order.OrderCode}\": {oldTotal:N0}đ → {order.TotalAmount:N0}đ",
            order.StoreRefCode, targetType: "ORDER", targetId: order.Id);

        return BaseResponse<string>.Success("Cập nhật giá thành công");
    }

    public async Task<BaseResponse<string>> CancelAsync(long id, long currentUserId, string refCode, bool refundToWallet, string? reason)
    {
        reason = reason?.Trim();

        if (string.IsNullOrWhiteSpace(reason))
            return BaseResponse<string>.Fail("Vui lòng chọn lý do huỷ đơn");

        if (reason.Length > 255)
            return BaseResponse<string>.Fail("Lý do huỷ tối đa 255 ký tự");

        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderHistory = _unitOfWork.GetRepository<OrderHistory>();

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var order = await repoOrder.FirstOrDefaultAsync(x => x.Id == id && x.StoreRefCode == store.RefCode);

        if (order is null)
            return BaseResponse<string>.Fail("Order not found");

        if (order.OrderStatus == OrderStatus.Cancelled || order.OrderStatus == OrderStatus.Refunded)
            return BaseResponse<string>.Fail("Order is already cancelled");

        if (!await LockOrderAsync(order))
            return BaseResponse<string>.Fail(OrderChangedMessage);

        var oldStatus = order.OrderStatus;

        // Đơn đã thanh toán vẫn huỷ được → "Đã hoàn" (rời khỏi doanh thu/lợi nhuận); hoàn tiền cho khách do đại lý tự xử lý.
        var wasPaid = oldStatus == OrderStatus.Paid;
        var newStatus = wasPaid ? OrderStatus.Refunded : OrderStatus.Cancelled;

        order.OrderStatus = newStatus;
        order.CancelReason = reason;
        order.UpdatedAt = DateTimeHelper.VnNow;
        order.UpdatedBy = currentUserId;

        repoOrder.Update(order);

        var restoredFoods = await RestoreFoodQuantitiesAsync(order, currentUserId);

        await repoOrderHistory.AddAsync(new OrderHistory
        {
            RefCode = refCode,
            OrderId = order.Id,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedNote = (wasPaid ? "Huỷ đơn đã thanh toán. " : "") + $"Lý do: {reason}",
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        });

        await _unitOfWork.SaveChangesAsync();

        var cancelledAt = DateTimeHelper.VnNow;
        await _unitOfWork.GetRepository<PaymentVoucher>().Query()
            .Where(x => x.OrderId == order.Id && x.Type == PaymentVoucherType.Receipt && x.Status == PaymentVoucherStatus.Completed)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, PaymentVoucherStatus.Cancelled)
                .SetProperty(x => x.CancelledAt, cancelledAt)
                .SetProperty(x => x.UpdatedAt, cancelledAt)
                .SetProperty(x => x.UpdatedBy, currentUserId));

        var refundedToWallet = false;

        if (refundToWallet && wasPaid && CanRefundToWallet(order))
        {
            var wallet = await _walletService.GetWalletAsync(order.CustomerAccountId, order.CustomerId, true);
            await _walletService.CreditAsync(wallet!.Id, WalletTransactionType.Refund, order.TotalAmount, order.Id, null, $"Hoàn tiền đơn {order.OrderCode}");

            if (!await _storeFinanceService.ChangeBalanceAsync(order.StoreRefCode, StoreBalanceTransactionType.WalletRefund, -order.TotalAmount, order.Id, $"Hoàn ví khách đơn {order.OrderCode}", currentUserId))
                return BaseResponse<string>.Fail("Số dư cửa hàng không đủ để hoàn vào ví khách, vui lòng chọn ghi nợ để tự trả khách hoặc nộp tiền cho hệ thống");

            refundedToWallet = true;
        }
        else if (wasPaid)
        {
            await _storeFinanceService.OpenStoreOwesDebtAsync(order, "Huỷ đơn đã thanh toán, chưa hoàn tiền cho khách");
        }
        else
        {
            await _storeFinanceService.VoidCustomerOwesAsync(order, currentUserId);
        }

        await NotifyCustomerOrderChangedAsync(order);
        await _loyaltyService.SyncOrderAsync(order);
        _customerOrderEmailService.QueueOrder(order.Id, CustomerOrderEmailKind.CancelledByStore);
        await _customerNotificationService.CreateForOrderAsync(order, CustomerNotificationTypes.OrderCancelled,
            $"Lý do: {reason}" + (refundedToWallet ? ". Đã hoàn tiền vào ví của bạn" : wasPaid ? ". Cửa hàng sẽ liên hệ hoàn tiền cho bạn" : ""));
        await BroadcastFoodQuantitiesAsync(order.StoreRefCode, restoredFoods);

        var cancellerName = await GetCustomerDisplayNameAsync(currentUserId);

        await _activityLogService.LogAsync(
            "Agent",
            currentUserId,
            cancellerName,
            "CANCEL_ORDER",
            (wasPaid
                ? $"Huỷ đơn hàng đã thanh toán \"{order.OrderCode}\", tổng tiền {order.TotalAmount:N0}đ" + (refundedToWallet ? " — đã hoàn tiền vào ví khách" : order.TotalAmount > 0 ? " — ghi nợ \"Tôi phải trả\" cho khách" : "")
                : $"Huỷ đơn hàng \"{order.OrderCode}\", tổng tiền {order.TotalAmount:N0}đ") + $". Lý do: {reason}",
            order.StoreRefCode, targetType: "ORDER", targetId: order.Id);

        return BaseResponse<string>.Success(
            refundedToWallet ? "Đã huỷ đơn và hoàn tiền vào ví khách"
            : wasPaid ? "Đã huỷ đơn, khoản cần trả khách được đưa vào ghi nợ"
            : "Cancel order successfully");
    }

    private async Task<bool> LockOrderAsync(Order order)
        => await _unitOfWork.GetRepository<Order>().Query()
            .Where(x => x.Id == order.Id
                        && x.OrderStatus == order.OrderStatus
                        && x.TotalAmount == order.TotalAmount
                        && x.CustomerAccountId == order.CustomerAccountId
                        && x.CustomerId == order.CustomerId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, DateTimeHelper.VnNow)) > 0;

    private async Task LockFoodsAsync(List<long> foodIds)
    {
        if (foodIds.Count > 0)
            await _unitOfWork.GetRepository<StoreFood>().Query()
                .Where(x => foodIds.Contains(x.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Quantity, x => x.Quantity));
    }

    private async Task NotifyCustomerOrderChangedAsync(Order order)
    {
        var notification = new OrderStatusChangedDto
        {
            OrderId = order.Id,
            OrderCode = order.OrderCode,
            OrderStatus = order.OrderStatus,
            TotalAmount = order.TotalAmount
        };

        if (!string.IsNullOrWhiteSpace(order.StoreRefCode))
            await _realtimeNotificationService.SendToStoreGroupAsync(order.StoreRefCode, "StoreOrderStatusChanged", notification);

        if (order.OrderSource == OrderSource.Pos && order.PaymentMethod != "WALLET")
            return;

        var deviceId = order.CustomerAccountId == null && order.CustomerId != null
            ? await _unitOfWork.GetRepository<Customer>().Query().AsNoTracking()
                .Where(x => x.Id == order.CustomerId).Select(x => x.DeviceId).FirstOrDefaultAsync()
            : null;

        await _realtimeNotificationService.NotifyCustomerOrderStatusChangedAsync(order.CustomerAccountId, deviceId, notification);
    }

    private static bool CanRefundToWallet(Order order)
        => (order.OrderSource != OrderSource.Pos || order.PaymentMethod == "WALLET") && order.TotalAmount > 0 && (order.CustomerAccountId != null || order.CustomerId != null);

    private async Task<(long? AccountId, long? CustomerId, string? CustomerName, Wallet? Wallet)> FindChargeTargetAsync(string customerRefCode, bool isGuest)
    {
        if (isGuest)
        {
            var customer = await _unitOfWork.GetRepository<Customer>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.RefCode == customerRefCode);

            return customer is null
                ? (null, null, null, null)
                : (null, customer.Id, customer.CustomerName, await _walletService.GetWalletAsync(null, customer.Id, false));
        }

        var account = await _unitOfWork.GetRepository<Account>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.RefCode == customerRefCode);

        return account is null
            ? (null, null, null, null)
            : (account.Id, null, await GetCustomerDisplayNameAsync(account.Id), await _walletService.GetWalletAsync(account.Id, null, false));
    }

    private IQueryable<Order> ChargeableOrders(string storeRefCode)
        => _unitOfWork.GetRepository<Order>().Query()
            .Where(x => x.StoreRefCode == storeRefCode
                        && x.OrderSource == OrderSource.Pos
                        && x.OrderStatus == OrderStatus.Paid
                        && x.PaymentMethod != "WALLET"
                        && x.TotalAmount > 0
                        && !x.IsDelete);

    public async Task<BaseResponse<WalletChargeInfoDto>> GetWalletChargeInfoAsync(long currentUserId, string customerRefCode, bool isGuest, string? keyword)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<WalletChargeInfoDto>.Fail("Store not found");

        var target = await FindChargeTargetAsync(customerRefCode, isGuest);

        if (target.Wallet is null || target.AccountId == store.OwnerAccountId)
            return BaseResponse<WalletChargeInfoDto>.Success(new WalletChargeInfoDto());

        var remaining = Math.Max(0, await _storeFinanceService.GetWalletRemainingAsync(target.Wallet.Id, store.RefCode, target.AccountId, target.CustomerId));

        var info = new WalletChargeInfoDto
        {
            WalletBalance = target.Wallet.Balance,
            RefundedRemaining = remaining,
            MaxAmount = Math.Min(target.Wallet.Balance, remaining)
        };

        if (info.MaxAmount <= 0)
            return BaseResponse<WalletChargeInfoDto>.Success(info);

        var query = ChargeableOrders(store.RefCode).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lowerKeyword = keyword.Trim().ToLower();
            query = query.Where(x => x.OrderCode.ToLower().Contains(lowerKeyword) || (x.Note != null && x.Note.ToLower().Contains(lowerKeyword)));
        }

        info.Orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .Take(50)
            .Select(x => new WalletChargeOrderDto
            {
                Id = x.Id,
                OrderCode = x.OrderCode,
                TotalAmount = x.TotalAmount,
                PaymentMethod = x.PaymentMethod,
                Note = x.Note,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();

        var orderIds = info.Orders.Select(x => x.Id).ToList();

        var items = await (
            from item in _unitOfWork.GetRepository<OrderItem>().Query().AsNoTracking()
            join food in _unitOfWork.GetRepository<StoreFood>().Query().AsNoTracking() on item.StoreFoodId equals food.Id
            where orderIds.Contains(item.OrderId)
            select new { item.OrderId, item.Quantity, food.FoodName }).ToListAsync();

        foreach (var order in info.Orders)
            order.Items = items.Where(x => x.OrderId == order.Id).Select(x => $"{x.Quantity}x {x.FoodName}").ToList();

        return BaseResponse<WalletChargeInfoDto>.Success(info);
    }

    public async Task<BaseResponse<string>> ChargeCustomerWalletAsync(long currentUserId, string refCode, string customerRefCode, bool isGuest, long orderId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var order = await ChargeableOrders(store.RefCode).FirstOrDefaultAsync(x => x.Id == orderId);

        if (order is null)
            return BaseResponse<string>.Fail("Chỉ trừ ví được cho đơn tại quầy đã thanh toán và chưa trừ ví");

        var target = await FindChargeTargetAsync(customerRefCode, isGuest);

        if (target.Wallet is null || target.AccountId == store.OwnerAccountId)
            return BaseResponse<string>.Fail("Khách hàng chưa có ví");

        if (!await LockOrderAsync(order))
            return BaseResponse<string>.Fail(OrderChangedMessage);

        // Trừ ví trước để khoá dòng ví, sau đó mới kiểm tra hạn mức
        if (await _walletService.TryDebitAsync(target.Wallet.Id, order.TotalAmount, order.Id, $"Thanh toán đơn đặt hộ {order.OrderCode}") is null)
            return BaseResponse<string>.Fail("Số dư ví của khách không đủ để trừ đơn này");

        if (await _storeFinanceService.GetWalletRemainingAsync(target.Wallet.Id, store.RefCode, target.AccountId, target.CustomerId) < 0)
            return BaseResponse<string>.Fail("Đơn vượt quá số tiền cửa hàng đã hoàn hoặc chi vào ví khách");

        await _storeFinanceService.ChangeBalanceAsync(store.RefCode, StoreBalanceTransactionType.WalletOrder, order.TotalAmount, order.Id, $"Trừ ví khách đơn đặt hộ {order.OrderCode}", currentUserId);

        var oldPaymentMethod = order.PaymentMethod;

        order.CustomerAccountId = target.AccountId;
        order.CustomerId = target.CustomerId;
        order.PaymentMethod = "WALLET";
        order.UpdatedAt = DateTimeHelper.VnNow;
        order.UpdatedBy = currentUserId;

        _unitOfWork.GetRepository<Order>().Update(order);

        await _unitOfWork.GetRepository<PaymentVoucher>().AddAsync(new PaymentVoucher
        {
            Code = PaymentVoucherService.GenerateCode(PaymentVoucherType.Receipt),
            StoreRefCode = store.RefCode,
            Type = PaymentVoucherType.Receipt,
            CustomerAccountId = target.AccountId,
            CustomerId = target.CustomerId,
            OrderId = order.Id,
            Amount = order.TotalAmount,
            Reason = "Trừ ví đơn đặt hộ",
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        });

        await _unitOfWork.GetRepository<OrderHistory>().AddAsync(new OrderHistory
        {
            RefCode = refCode,
            OrderId = order.Id,
            OldStatus = order.OrderStatus,
            NewStatus = order.OrderStatus,
            ChangedNote = $"Trừ ví khách {target.CustomerName} (trước đó: {(oldPaymentMethod == "CASH" ? "tiền mặt" : "chuyển khoản")})",
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        });

        await _unitOfWork.SaveChangesAsync();
        await NotifyCustomerOrderChangedAsync(order);
        await _loyaltyService.SyncOrderAsync(order);
        _customerOrderEmailService.QueueOrder(order.Id, CustomerOrderEmailKind.Paid);

        await _activityLogService.LogAsync(
            "Agent",
            currentUserId,
            await GetCustomerDisplayNameAsync(currentUserId),
            "CHARGE_CUSTOMER_WALLET",
            $"Trừ {order.TotalAmount:N0}đ từ ví khách \"{target.CustomerName}\" cho đơn đặt hộ \"{order.OrderCode}\"",
            store.RefCode, targetType: "ORDER", targetId: order.Id);

        return BaseResponse<string>.Success(order.OrderCode, $"Đã trừ {order.TotalAmount:N0}đ từ ví khách");
    }

    public async Task<BaseResponse<CancelOrderImpactDto>> GetCancelImpactAsync(long id, long currentUserId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<CancelOrderImpactDto>.Fail("Store not found");

        var order = await _unitOfWork.GetRepository<Order>().FirstOrDefaultAsync(x => x.Id == id && x.StoreRefCode == store.RefCode);

        if (order is null)
            return BaseResponse<CancelOrderImpactDto>.Fail("Order not found");

        var items = await _unitOfWork.GetRepository<OrderItem>()
            .Query()
            .AsNoTracking()
            .Where(x => x.OrderId == order.Id)
            .Select(x => new { x.StoreFoodId, x.Quantity, x.TotalPrice, x.CostPrice, x.PromotionName })
            .ToListAsync();

        var redeemedPromotionNames = await (
            from redemption in _unitOfWork.GetRepository<PromotionRedemption>().Query().AsNoTracking()
            join promotion in _unitOfWork.GetRepository<Promotion>().Query().AsNoTracking()
                on redemption.PromotionId equals promotion.Id
            where redemption.OrderId == order.Id
            select promotion.Name)
            .ToListAsync();

        string? customerName = null;

        if (order.CustomerAccountId.HasValue)
        {
            customerName = await GetCustomerDisplayNameAsync(order.CustomerAccountId.Value);
        }
        else if (order.CustomerId.HasValue)
        {
            customerName = (await _unitOfWork.GetRepository<Customer>().FirstOrDefaultAsync(x => x.Id == order.CustomerId.Value))?.CustomerName;
        }

        var cost = items.Sum(x => x.Quantity * x.CostPrice);

        var settings = (await _walletService.GetSettingsAsync()).Data!;
        var canRefundToWallet = order.OrderStatus == OrderStatus.Paid && CanRefundToWallet(order);
        string? refundBlockedReason = null;

        if (canRefundToWallet)
        {
            var balance = await _unitOfWork.GetRepository<StoreBalance>().Query().AsNoTracking()
                .Where(x => x.StoreRefCode == store.RefCode)
                .Select(x => x.Balance)
                .FirstOrDefaultAsync();
            var limit = settings.StoreNegativeLimit ?? 0;

            if (balance - order.TotalAmount < -limit)
            {
                canRefundToWallet = false;
                refundBlockedReason = $"Không thể hoàn vào ví khách: số dư quyết toán của cửa hàng là {balance:N0}đ, chỉ được âm tối đa {limit:N0}đ. Khoản này sẽ được đưa vào ghi nợ để bạn tự trả khách.";
            }
        }

        return BaseResponse<CancelOrderImpactDto>.Success(new CancelOrderImpactDto
        {
            OrderCode = order.OrderCode,
            IsPaid = order.OrderStatus == OrderStatus.Paid,
            PaymentMethod = order.PaymentMethod,
            OrderDate = order.CreatedAt,
            TotalAmount = order.TotalAmount,
            CostAmount = cost,
            ProfitAmount = items.Sum(x => x.TotalPrice) - cost,
            RestockQuantity = items.Sum(x => x.Quantity),
            RestockFoodCount = items.Select(x => x.StoreFoodId).Distinct().Count(),
            PromotionNames = items
                .Where(x => !string.IsNullOrWhiteSpace(x.PromotionName))
                .Select(x => x.PromotionName!)
                .Concat(redeemedPromotionNames)
                .Distinct()
                .ToList(),
            CustomerName = customerName,
            CanRefundToWallet = canRefundToWallet,
            RefundToWalletDefault = settings.RefundToWalletByDefault,
            RefundToWalletBlockedReason = refundBlockedReason
        });
    }

    public Task<BaseResponse<CustomerOrderSummaryDto>> GetMyOrderSummaryAsync(long currentUserId)
        => SummarizeOrdersAsync(_unitOfWork.GetRepository<Order>().Query().Where(x => x.CustomerAccountId == currentUserId));

    public Task<BaseResponse<CustomerOrderSummaryDto>> GetGuestOrderSummaryAsync(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return Task.FromResult(BaseResponse<CustomerOrderSummaryDto>.Success(new CustomerOrderSummaryDto()));

        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        return SummarizeOrdersAsync(_unitOfWork.GetRepository<Order>().Query()
            .Where(x => x.CustomerAccountId == null && repoCustomer.Query().Any(c => c.Id == x.CustomerId && c.DeviceId == deviceId)));
    }

    private static async Task<BaseResponse<CustomerOrderSummaryDto>> SummarizeOrdersAsync(IQueryable<Order> query)
    {
        var summary = await query.AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new CustomerOrderSummaryDto
            {
                TotalOrders = g.Count(),
                PaidOrders = g.Count(x => x.OrderStatus == OrderStatus.Paid),
                CancelledOrders = g.Count(x => x.OrderStatus == OrderStatus.Cancelled || x.OrderStatus == OrderStatus.Refunded),
                TotalSpent = g.Where(x => x.OrderStatus == OrderStatus.Paid).Sum(x => (decimal?)x.TotalAmount) ?? 0
            })
            .FirstOrDefaultAsync();

        return BaseResponse<CustomerOrderSummaryDto>.Success(summary ?? new CustomerOrderSummaryDto());
    }

    public async Task<BaseTableResponse<OrderResponseDto>> GetGuestOrdersAsync(string deviceId, int page, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return new BaseTableResponse<OrderResponseDto> { Items = [], Page = 1, PageSize = pageSize, TotalRecords = 0 };

        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 10 : pageSize;

        var query = repoOrder
            .Query()
            .AsNoTracking()
            .Where(x => x.CustomerAccountId == null && repoCustomer.Query().Any(c => c.Id == x.CustomerId && c.DeviceId == deviceId));

        var totalRecords = await query.CountAsync();

        var items = await (
             from order in query

             join customer in repoCustomer.Query().AsNoTracking()
                 on order.CustomerId equals customer.Id

             orderby order.Id descending

             select new OrderResponseDto
             {
                 Id = order.Id,
                 OrderCode = order.OrderCode,
                 RefCode = order.RefCode,
                 CustomerAccountId = order.CustomerAccountId,

                 CustomerName = customer.CustomerName,

                 StoreRefCode = order.StoreRefCode,
                 TotalAmount = order.TotalAmount,
                 OrderStatus = order.OrderStatus,
                 PaymentMethod = order.PaymentMethod,
                 Note = order.Note,
                 CancelReason = order.CancelReason,
                 LoyaltyDiscount = order.LoyaltyDiscount,
                 CreatedAt = order.CreatedAt,
                 OrderSource = order.OrderSource,
                 OrderType = order.OrderType,
                 DeliveryPhone = order.DeliveryPhone,
                 DeliveryProvinceCode = order.DeliveryProvinceCode,
                 DeliveryProvinceName = order.DeliveryProvinceName,
                 DeliveryWardCode = order.DeliveryWardCode,
                 DeliveryWardName = order.DeliveryWardName,
                 DeliveryStreet = order.DeliveryStreet,
                 DeliveryLatitude = order.DeliveryLatitude,
                 DeliveryLongitude = order.DeliveryLongitude,
                 Items = new List<OrderItemResponseDto>()
             })
             .Skip((page - 1) * pageSize)
             .Take(pageSize)
             .ToListAsync();

        var orderIds = items
            .Select(x => x.Id)
            .ToList();

        var orderItems = await (
            from orderItem in repoOrderItem.Query().AsNoTracking()
            join food in repoFood.Query().AsNoTracking()
                on orderItem.StoreFoodId equals food.Id
            where orderIds.Contains(orderItem.OrderId)
            select new OrderItemResponseDto
            {
                Id = orderItem.Id,
                OrderId = orderItem.OrderId,
                StoreFoodId = orderItem.StoreFoodId,
                FoodName = food.FoodName,
                ProductCode = food.ProductCode,
                ThumbnailUrl = food.ThumbnailUrl,
                Quantity = orderItem.Quantity,
                UnitPrice = orderItem.UnitPrice,
                TotalPrice = orderItem.TotalPrice,
                OriginalUnitPrice = orderItem.OriginalUnitPrice,
                PromotionId = orderItem.PromotionId,
                PromotionName = orderItem.PromotionName,
                Note = orderItem.Note
            })
            .ToListAsync();
        await FillOrderItemOptionsAsync(orderItems);

        foreach (var item in orderItems)
        {
            item.ThumbnailUrl = BuildFoodThumbnailUrl(item.ThumbnailUrl);
        }
        foreach (var order in items)
        {
            order.Items = orderItems
                .Where(x => x.OrderId == order.Id)
                .ToList();
        }

        return new BaseTableResponse<OrderResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords
        };
    }

    public async Task<BaseResponse<string>> CancelByCustomerAsync(long id, long currentUserId)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();

        var order = await repoOrder.FirstOrDefaultAsync(x => x.Id == id && x.CustomerAccountId == currentUserId);

        if (order is null)
            return BaseResponse<string>.Fail("Order not found");

        var customerName = await GetCustomerDisplayNameAsync(currentUserId);

        return await CancelOwnOrderAsync(order, "Customer", currentUserId, customerName);
    }

    public async Task<BaseResponse<string>> CancelByGuestAsync(long id, string deviceId)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        if (string.IsNullOrWhiteSpace(deviceId))
            return BaseResponse<string>.Fail("Order not found");

        var customer = await repoCustomer.FirstOrDefaultAsync(x => x.DeviceId == deviceId && x.LinkedAccountId == null);

        if (customer is null)
            return BaseResponse<string>.Fail("Order not found");

        var order = await repoOrder.FirstOrDefaultAsync(x => x.Id == id && x.CustomerAccountId == null && x.CustomerId == customer.Id);

        if (order is null)
            return BaseResponse<string>.Fail("Order not found");

        return await CancelOwnOrderAsync(order, "Guest", customer.Id, customer.CustomerName);
    }

    private async Task<BaseResponse<string>> CancelOwnOrderAsync(Order order, string actorType, long actorId, string? actorName)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoOrderHistory = _unitOfWork.GetRepository<OrderHistory>();

        if (order.OrderStatus == OrderStatus.Cancelled || order.OrderStatus == OrderStatus.Refunded)
            return BaseResponse<string>.Fail("Đơn hàng đã được huỷ trước đó");

        if (order.OrderStatus == OrderStatus.Paid)
            return BaseResponse<string>.Fail("Đơn hàng đã thanh toán, vui lòng liên hệ cửa hàng để huỷ");

        if (!await LockOrderAsync(order))
            return BaseResponse<string>.Fail(OrderChangedMessage);

        var oldStatus = order.OrderStatus;

        order.OrderStatus = OrderStatus.Cancelled;
        order.UpdatedAt = DateTimeHelper.VnNow;
        repoOrder.Update(order);

        var restoredFoods = await RestoreFoodQuantitiesAsync(order, actorType == "Customer" ? actorId : 0);

        await repoOrderHistory.AddAsync(new OrderHistory
        {
            RefCode = order.RefCode,
            OrderId = order.Id,
            OldStatus = oldStatus,
            NewStatus = OrderStatus.Cancelled,
            ChangedNote = "Khách huỷ đơn",
            CreatedAt = DateTimeHelper.VnNow
        });

        await _unitOfWork.SaveChangesAsync();

        await _storeFinanceService.VoidCustomerOwesAsync(order, null);
        await _loyaltyService.SyncOrderAsync(order);
        _customerOrderEmailService.QueueOrder(order.Id, CustomerOrderEmailKind.CancelledByCustomer);
        await BroadcastFoodQuantitiesAsync(order.StoreRefCode, restoredFoods);
        await NotifyCustomerOrderChangedAsync(order);

        await _activityLogService.LogAsync(
            actorType,
            actorId,
            actorName,
            "CANCEL_ORDER",
            $"Khách huỷ đơn hàng \"{order.OrderCode}\", tổng tiền {order.TotalAmount:N0}đ",
            order.StoreRefCode, targetType: "ORDER", targetId: order.Id);

        return BaseResponse<string>.Success("Đã huỷ đơn hàng");
    }

    public async Task<BaseResponse<string>> GetPaymentStatusAsync(string orderCode)
    {
        var order = await _unitOfWork.GetRepository<Order>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.OrderCode == orderCode);

        if (order is null) return BaseResponse<string>.Fail("Order not found");

        // UNPAID | PAID | CANCELLED | REFUNDED — CANCELLED để FE ngừng chờ/đóng popup QR.
        return BaseResponse<string>.Success(EnumCode.ToCode(order.OrderStatus));
    }

    public async Task<BaseResponse<string?>> CheckPendingOrderAsync(string deviceId)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        var order = await (
            from o in repoOrder.Query()
            join c in repoCustomer.Query()
                on o.CustomerId equals c.Id
            where c.DeviceId == deviceId
                && o.OrderStatus == OrderStatus.Unpaid
                && o.PaymentMethod == "BANK_TRANSFER"
                && !o.IsDelete
            orderby o.CreatedAt descending
            select o
        ).FirstOrDefaultAsync();

        if (order is null)
        {
            return BaseResponse<string?>.Success(null);
        }

        return BaseResponse<string?>.Success(order.OrderCode);
    }

    private sealed class PromotionPricingContext
    {
        public PromotionPricingContext(
            Dictionary<long, (decimal Price, PromotionResponseDto Promotion)> fixedPriceMap,
            Dictionary<long, (PromotionDiscountItemResponseDto Item, PromotionResponseDto Promotion)> discountMap,
            List<PromotionResponseDto> giftPromotions,
            List<PromotionResponseDto> storeWideDiscountPromotions)
        {
            FixedPriceMap = fixedPriceMap;
            DiscountMap = discountMap;
            GiftPromotions = giftPromotions;
            StoreWideDiscountPromotions = storeWideDiscountPromotions;
        }

        // StoreFoodId -> (giá đồng giá, promotion sở hữu) — cần Promotion để kiểm tra điều kiện
        // (mua tối thiểu) trước khi áp giá, không áp vô điều kiện như trước.
        public Dictionary<long, (decimal Price, PromotionResponseDto Promotion)> FixedPriceMap { get; }
        public Dictionary<long, (PromotionDiscountItemResponseDto Item, PromotionResponseDto Promotion)> DiscountMap { get; }
        public List<PromotionResponseDto> GiftPromotions { get; }

        // PRODUCT_DISCOUNT dạng ApplyToAllProducts = true (khách tự chọn 1 món nhận giảm giá)
        public List<PromotionResponseDto> StoreWideDiscountPromotions { get; }

        // StoreFoodId -> (giá đã giảm, khuyến mãi áp dụng), được điền bởi ValidateSelectedStoreWideDiscountsAsync
        // trước khi tính giá từng dòng đơn hàng.
        public Dictionary<long, (decimal Price, long PromotionId, string PromotionName)> StoreWideDiscountOverrides { get; set; } = new();
    }

    /// <summary>
    /// Nạp các promotion đang ACTIVE của store, chỉ giữ lại những promotion KHÔNG cần mã
    /// (tự động áp dụng) hoặc promotion có promotion_code khớp đúng với <paramref name="promoCode"/>
    /// khách nhập. Nếu khách nhập mã nhưng không khớp promotion nào đang active, trả về lỗi.
    /// </summary>
    private async Task<(PromotionPricingContext? Context, string? Error)> LoadPromotionContextAsync(string storeRefCode, string? promoCode)
    {
        var response = await _promotionService.GetActiveByStoreRefCodeAsync(storeRefCode);
        var allPromotions = response.Data ?? new List<PromotionResponseDto>();

        var normalizedCode = string.IsNullOrWhiteSpace(promoCode) ? null : promoCode.Trim();

        if (normalizedCode != null &&
            !allPromotions.Any(p => string.Equals(p.PromotionCode, normalizedCode, StringComparison.OrdinalIgnoreCase)))
        {
            return (null, "Mã giảm giá không hợp lệ hoặc đã hết hạn");
        }

        var promotions = allPromotions
            .Where(p => p.PromotionCode is null || string.Equals(p.PromotionCode, normalizedCode, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var fixedPriceMap = promotions
            .Where(p => p.PromotionType == "FIXED_PRICE")
            .SelectMany(p => p.FixedPriceItems.Select(i => (Item: i, Promotion: p)))
            .GroupBy(x => x.Item.StoreFoodId)
            .ToDictionary(g => g.Key, g => (g.First().Item.FixedPrice, g.First().Promotion));

        var discountMap = promotions
            .Where(p => p.PromotionType == "PRODUCT_DISCOUNT" && !p.ApplyToAllProducts)
            .SelectMany(p => p.DiscountItems.Select(i => (Item: i, Promotion: p)))
            .GroupBy(x => x.Item.StoreFoodId)
            .ToDictionary(g => g.Key, g => (g.First().Item, g.First().Promotion));

        var giftPromotions = promotions
            .Where(p => p.PromotionType == "BUY_X_GET_Y")
            .ToList();

        var storeWideDiscountPromotions = promotions
            .Where(p => p.PromotionType == "PRODUCT_DISCOUNT" && p.ApplyToAllProducts)
            .ToList();

        return (new PromotionPricingContext(fixedPriceMap, discountMap, giftPromotions, storeWideDiscountPromotions), null);
    }

    /// <summary>
    /// Chương trình có điều kiện (mua tối thiểu số tiền/số lượng) đã đạt hay chưa — tính trên
    /// <paramref name="originalSubtotal"/>/<paramref name="totalQuantity"/> của TOÀN đơn hàng theo
    /// giá GỐC (chưa áp bất kỳ khuyến mãi nào), để tránh vòng lặp phụ thuộc (giá phụ thuộc điều
    /// kiện, điều kiện lại phụ thuộc giá).
    /// </summary>
    private static bool IsPromotionConditionMet(PromotionResponseDto promotion, decimal originalSubtotal, int totalQuantity)
    {
        return promotion.ConditionType switch
        {
            "MIN_ORDER_AMOUNT" => originalSubtotal >= (promotion.ConditionMinAmount ?? decimal.MaxValue),
            "MIN_QUANTITY" => totalQuantity >= (promotion.ConditionMinQuantity ?? int.MaxValue),
            _ => true
        };
    }

    /// <summary>
    /// Giá của món theo các promotion FIXED_PRICE / PRODUCT_DISCOUNT (chọn sẵn danh sách món) —
    /// KHÔNG bao gồm giảm giá "toàn bộ sản phẩm" (ApplyToAllProducts), vì loại đó chỉ giảm cho đúng
    /// 1 đơn vị của món khách chọn (xem <see cref="ComputeLineTotal"/>), không áp cho cả dòng.
    /// Chỉ áp giá khuyến mãi nếu chương trình đó ĐÃ ĐẠT điều kiện (nếu có) trên toàn đơn hàng.
    /// </summary>
    private static (decimal Price, long? PromotionId, string? PromotionName) GetBasePrice(StoreFood food, PromotionPricingContext context, decimal originalSubtotal, int totalQuantity)
    {
        if (food.Price <= 0)
            return (food.Price, null, null);

        if (context.FixedPriceMap.TryGetValue(food.Id, out var fixedEntry) &&
            fixedEntry.Price < food.Price &&
            IsPromotionConditionMet(fixedEntry.Promotion, originalSubtotal, totalQuantity))
            return (fixedEntry.Price, fixedEntry.Promotion.Id, fixedEntry.Promotion.Name);

        if (context.DiscountMap.TryGetValue(food.Id, out var discountEntry) &&
            IsPromotionConditionMet(discountEntry.Promotion, originalSubtotal, totalQuantity))
        {
            var discount = discountEntry.Item;
            decimal price;

            if (discount.DiscountType == "PERCENT")
            {
                var discountAmount = food.Price * discount.DiscountValue / 100m;

                if (discount.MaxDiscountAmount.HasValue)
                    discountAmount = Math.Min(discountAmount, discount.MaxDiscountAmount.Value);

                price = Math.Max(food.Price - discountAmount, 0);
            }
            else
            {
                price = Math.Max(food.Price - discount.DiscountValue, 0);
            }

            return (price, discountEntry.Promotion.Id, discountEntry.Promotion.Name);
        }

        return (food.Price, null, null);
    }

    /// <summary>
    /// Tổng tiền của 1 dòng đơn hàng (1 món x số lượng). Nếu món này là món khách chọn để nhận giảm
    /// giá "toàn bộ sản phẩm", CHỈ 1 đơn vị được tính giá đã giảm — phần còn lại (nếu số lượng > 1)
    /// vẫn tính giá bình thường, vì chương trình chỉ cho giảm đúng 1 sản phẩm/lần dùng.
    /// </summary>
    private static decimal ComputeLineTotal(
        StoreFood food, int quantity, decimal optionAmount, PromotionPricingContext context,
        decimal originalSubtotal, int totalQuantity)
    {
        var (basePrice, _, _) = GetBasePrice(food, context, originalSubtotal, totalQuantity);

        if (context.StoreWideDiscountOverrides.TryGetValue(food.Id, out var overrideEntry))
            return basePrice * (quantity - 1) + overrideEntry.Price + optionAmount * quantity;

        return (basePrice + optionAmount) * quantity;
    }

    /// <summary>
    /// Kiểm tra các quà tặng khách chọn (Mua X tặng Y): mỗi chương trình chỉ được chọn 1 quà,
    /// chương trình/quà phải còn hiệu lực, và điều kiện "mua X" (tính trên tổng giỏ hàng) phải đạt.
    /// </summary>
    private static (List<(long StoreFoodId, int Quantity)> Gifts, string? Error) ValidateSelectedGifts(
        PromotionPricingContext context,
        List<SelectedGiftRequestDto>? selectedGifts,
        decimal subtotal,
        int totalQuantity)
    {
        var gifts = new List<(long StoreFoodId, int Quantity)>();

        if (selectedGifts is null || selectedGifts.Count == 0)
            return (gifts, null);

        if (selectedGifts.Select(x => x.PromotionId).Distinct().Count() != selectedGifts.Count)
            return (gifts, "Chỉ được chọn 1 quà tặng cho mỗi chương trình");

        foreach (var selected in selectedGifts)
        {
            var promotion = context.GiftPromotions.FirstOrDefault(p => p.Id == selected.PromotionId);

            if (promotion is null)
                return (gifts, "Chương trình quà tặng không còn hiệu lực");

            var gift = promotion.GiftItems.FirstOrDefault(g => g.StoreFoodId == selected.StoreFoodId);

            if (gift is null)
                return (gifts, "Quà tặng không hợp lệ");

            var conditionMet = promotion.ConditionType switch
            {
                "MIN_ORDER_AMOUNT" => subtotal >= (promotion.ConditionMinAmount ?? decimal.MaxValue),
                "MIN_QUANTITY" => totalQuantity >= (promotion.ConditionMinQuantity ?? int.MaxValue),
                _ => false
            };

            if (!conditionMet)
                return (gifts, $"Chưa đủ điều kiện để nhận quà từ chương trình \"{promotion.Name}\"");

            gifts.Add((gift.StoreFoodId, gift.GiftQuantity));
        }

        return (gifts, null);
    }

    /// <summary>
    /// Validate món khách chọn để nhận giảm giá cho các promotion PRODUCT_DISCOUNT dạng
    /// "áp dụng toàn bộ sản phẩm" (ApplyToAllProducts): món phải nằm trong đơn hàng, promotion còn
    /// hiệu lực, và khách (theo tài khoản đăng nhập hoặc theo Customer/deviceId với khách vãng lai)
    /// chưa từng dùng promotion này trước đó — mỗi khách chỉ được dùng 1 lần.
    /// </summary>
    private async Task<(Dictionary<long, (decimal Price, long PromotionId, string PromotionName)> Overrides, string? Error)> ValidateSelectedStoreWideDiscountsAsync(
        PromotionPricingContext context,
        List<SelectedStoreWideDiscountRequestDto>? selected,
        List<StoreFood> foods,
        long? customerAccountId,
        long? customerId,
        bool bypassCustomerLimit = false)
    {
        var overrides = new Dictionary<long, (decimal Price, long PromotionId, string PromotionName)>();

        if (selected is null || selected.Count == 0)
            return (overrides, null);

        if (selected.Select(x => x.PromotionId).Distinct().Count() != selected.Count)
            return (overrides, "Chỉ được chọn 1 sản phẩm cho mỗi chương trình giảm giá");

        // Chương trình chỉ xét cho khách đã tồn tại trong hệ thống (đã đăng nhập, hoặc khách vãng lai
        // đã có record Customer từ trước — tức đã từng đặt hàng). Khách vãng lai hoàn toàn mới (chưa
        // từng có Customer nào ứng với deviceId) không đủ điều kiện — nếu không, ai cũng chỉ cần xoá
        // deviceId/dùng thiết bị khác để "reset" lượt dùng, phá vỡ giới hạn 1 lần/khách.
        // Riêng chủ cửa hàng bán tại quầy (POS) được tự áp chương trình cho khách, không bị giới hạn 1 lần/khách.
        if (!bypassCustomerLimit && customerAccountId is null && customerId is null)
            return (overrides, "Chương trình chỉ áp dụng cho khách hàng đã từng đặt hàng hoặc đã đăng nhập");

        var repoRedemption = _unitOfWork.GetRepository<PromotionRedemption>();

        foreach (var item in selected)
        {
            var promotion = context.StoreWideDiscountPromotions.FirstOrDefault(p => p.Id == item.PromotionId);

            if (promotion is null)
                return (overrides, "Chương trình giảm giá không còn hiệu lực");

            var food = foods.FirstOrDefault(f => f.Id == item.StoreFoodId);

            if (food is null)
                return (overrides, "Sản phẩm được chọn giảm giá phải nằm trong đơn hàng");

            var alreadyRedeemed = !bypassCustomerLimit && await repoRedemption.AnyAsync(x =>
                x.PromotionId == promotion.Id &&
                ((customerAccountId != null && x.CustomerAccountId == customerAccountId) ||
                 (customerId != null && x.CustomerId == customerId)));

            if (alreadyRedeemed)
                return (overrides, $"Bạn đã sử dụng chương trình \"{promotion.Name}\" rồi");

            var discountAmount = promotion.DiscountType == "PERCENT"
                ? food.Price * (promotion.DiscountValue ?? 0) / 100m
                : (promotion.DiscountValue ?? 0);

            if (promotion.DiscountType == "PERCENT" && promotion.MaxDiscountAmount.HasValue)
                discountAmount = Math.Min(discountAmount, promotion.MaxDiscountAmount.Value);

            overrides[food.Id] = (Math.Max(food.Price - discountAmount, 0), promotion.Id, promotion.Name);
        }

        return (overrides, null);
    }

    private async Task SavePromotionRedemptionsAsync(
        List<SelectedStoreWideDiscountRequestDto>? selected,
        PromotionPricingContext context,
        long orderId,
        long? customerAccountId,
        long? customerId)
    {
        if (selected is null || selected.Count == 0)
            return;

        var repoRedemption = _unitOfWork.GetRepository<PromotionRedemption>();
        var now = DateTimeHelper.VnNow;

        foreach (var item in selected)
        {
            if (!context.StoreWideDiscountOverrides.ContainsKey(item.StoreFoodId))
                continue;

            await repoRedemption.AddAsync(new PromotionRedemption
            {
                PromotionId = item.PromotionId,
                StoreFoodId = item.StoreFoodId,
                OrderId = orderId,
                CustomerAccountId = customerAccountId,
                CustomerId = customerId,
                CreatedAt = now,
                CreatedBy = customerAccountId
            });
        }

        await _unitOfWork.SaveChangesAsync();
    }

    /// <summary>
    /// Tạo OrderItem cho 1 dòng đơn hàng. Nếu món này được chọn nhận giảm giá "toàn bộ sản phẩm" và
    /// số lượng > 1, tách thành 2 dòng OrderItem: 1 dòng số lượng 1 ở giá đã giảm, phần còn lại ở giá
    /// bình thường — vì chương trình chỉ giảm đúng 1 sản phẩm, không nhân theo số lượng.
    /// </summary>
    private async Task AddOrderItemsForLineAsync(
        IRepository<OrderItem> repoOrderItem,
        IRepository<OrderItemOption> repoOrderItemOption,
        string refCode,
        long orderId,
        StoreFood food,
        int quantity,
        List<CreateOrderItemOptionRequestDto>? options,
        PromotionPricingContext context,
        long? currentUserId,
        decimal originalSubtotal,
        int totalQuantity,
        string? note)
    {
        var optionAmount = options?.Sum(x => x.AdditionalPrice) ?? 0;
        var (basePrice, basePromotionId, basePromotionName) = GetBasePrice(food, context, originalSubtotal, totalQuantity);
        var originalUnitPrice = food.Price + optionAmount;

        if (context.StoreWideDiscountOverrides.TryGetValue(food.Id, out var overrideEntry))
        {
            var discountedLineUnitPrice = overrideEntry.Price + optionAmount;

            await AddSingleOrderItemAsync(
                repoOrderItem, repoOrderItemOption, refCode, orderId, food.Id, food.CostPrice,
                1, discountedLineUnitPrice, discountedLineUnitPrice, originalUnitPrice,
                overrideEntry.PromotionId, overrideEntry.PromotionName, options, currentUserId, note);

            if (quantity > 1)
            {
                var remainingQuantity = quantity - 1;
                var remainingUnitPrice = basePrice + optionAmount;

                await AddSingleOrderItemAsync(
                    repoOrderItem, repoOrderItemOption, refCode, orderId, food.Id, food.CostPrice,
                    remainingQuantity, remainingUnitPrice, remainingUnitPrice * remainingQuantity, originalUnitPrice,
                    basePromotionId, basePromotionName, options, currentUserId, note);
            }
        }
        else
        {
            var unitPrice = basePrice + optionAmount;

            await AddSingleOrderItemAsync(
                repoOrderItem, repoOrderItemOption, refCode, orderId, food.Id, food.CostPrice,
                quantity, unitPrice, unitPrice * quantity, originalUnitPrice,
                basePromotionId, basePromotionName, options, currentUserId, note);
        }
    }

    private async Task AddSingleOrderItemAsync(
        IRepository<OrderItem> repoOrderItem,
        IRepository<OrderItemOption> repoOrderItemOption,
        string refCode,
        long orderId,
        long storeFoodId,
        decimal costPrice,
        int quantity,
        decimal unitPrice,
        decimal totalPrice,
        decimal originalUnitPrice,
        long? promotionId,
        string? promotionName,
        List<CreateOrderItemOptionRequestDto>? options,
        long? currentUserId,
        string? note)
    {
        var orderItem = new OrderItem
        {
            RefCode = refCode,
            OrderId = orderId,
            StoreFoodId = storeFoodId,
            Quantity = quantity,
            UnitPrice = unitPrice,
            CostPrice = costPrice,
            TotalPrice = totalPrice,
            OriginalUnitPrice = originalUnitPrice,
            PromotionId = promotionId,
            PromotionName = promotionName,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        };

        await repoOrderItem.AddAsync(orderItem);
        await _unitOfWork.SaveChangesAsync();

        if (options != null && options.Any())
        {
            foreach (var option in options)
            {
                await repoOrderItemOption.AddAsync(new OrderItemOption
                {
                    RefCode = refCode,
                    OrderItemId = orderItem.Id,
                    OptionGroupId = option.OptionGroupId,
                    OptionGroupName = option.OptionGroupName,
                    OptionId = option.OptionId,
                    OptionName = option.OptionName,
                    AdditionalPrice = option.AdditionalPrice,
                    CreatedAt = DateTimeHelper.VnNow,
                    CreatedBy = currentUserId
                });
            }
        }
    }

    private static readonly System.Text.RegularExpressions.Regex VnPhoneRegex = new(@"^(0|\+84)\d{9,10}$");

    /// <summary>
    /// Kiểm tra thông tin nhận hàng cho đơn Delivery — gọi TRƯỚC khi trừ tồn kho.
    /// Tất cả đều KHÔNG bắt buộc (khách nhập ở trang "Thông tin nhận hàng", chưa nhập vẫn đặt đơn được);
    /// chỉ kiểm tra định dạng những gì có gửi lên.
    /// Tỉnh/Phường lấy từ danh mục open-source (FE gọi trực tiếp) nên nhận cả mã và tên từ FE.
    /// </summary>
    private static (DeliveryAddress? Address, string? Error) ResolveDeliveryAddress(CreateOrderRequestDto request)
    {
        var phone = TrimToNull(request.DeliveryPhone?.Replace(" ", "").Replace(".", "").Replace("-", ""));

        if (phone is not null && !VnPhoneRegex.IsMatch(phone))
            return (null, "Số điện thoại nhận hàng không hợp lệ");

        var lat = request.DeliveryLatitude;
        var lng = request.DeliveryLongitude;

        if (lat.HasValue != lng.HasValue ||
            (lat.HasValue && (lat < -90 || lat > 90 || lng < -180 || lng > 180)))
            return (null, "Vị trí trên bản đồ không hợp lệ");

        var provinceCode = TrimToNull(request.DeliveryProvinceCode);
        var provinceName = TrimToNull(request.DeliveryProvinceName);
        var wardCode = TrimToNull(request.DeliveryWardCode);
        var wardName = TrimToNull(request.DeliveryWardName);
        var street = TrimToNull(request.DeliveryStreet);

        if ((provinceCode?.Length ?? 0) > 10 || (wardCode?.Length ?? 0) > 10 ||
            (provinceName?.Length ?? 0) > 255 || (wardName?.Length ?? 0) > 255)
            return (null, "Tỉnh/Thành phố hoặc Phường/Xã không hợp lệ");

        if ((street?.Length ?? 0) > 500)
            return (null, "Địa chỉ quá dài (tối đa 500 ký tự)");

        return (new DeliveryAddress
        {
            Phone = phone,
            ProvinceCode = provinceCode,
            ProvinceName = provinceName,
            WardCode = wardCode,
            WardName = wardName,
            Street = street,
            Latitude = lat.HasValue ? Math.Round(lat.Value, 6) : null,
            Longitude = lng.HasValue ? Math.Round(lng.Value, 6) : null
        }, null);
    }

    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Cố ý dùng class thường (không phải record): AddAutoServices đăng ký DI mọi class có implement interface,
    // record tự implement IEquatable<> nên sẽ bị đăng ký nhầm và làm app lỗi khi khởi động.
    private sealed class DeliveryAddress
    {
        public string? Phone { get; init; }
        public string? ProvinceCode { get; init; }
        public string? ProvinceName { get; init; }
        public string? WardCode { get; init; }
        public string? WardName { get; init; }
        public string? Street { get; init; }
        public decimal? Latitude { get; init; }
        public decimal? Longitude { get; init; }

        public void ApplyTo(Order order)
        {
            order.OrderType = OrderType.Delivery;
            order.DeliveryPhone = Phone;
            order.DeliveryProvinceCode = ProvinceCode;
            order.DeliveryProvinceName = ProvinceName;
            order.DeliveryWardCode = WardCode;
            order.DeliveryWardName = WardName;
            order.DeliveryStreet = Street;
            order.DeliveryLatitude = Latitude;
            order.DeliveryLongitude = Longitude;
        }
    }

    private async Task BroadcastNewOrderAsync(Order order, string customerName)
    {
        // Lưu thông báo trước để chủ cửa hàng vẫn xem được sau khi reload / lúc offline, rồi mới đẩy realtime.
        var notification = await _storeNotificationService.CreateNewOrderAsync(order, customerName);
        await _customerNotificationService.CreateForOrderAsync(order, CustomerNotificationTypes.OrderCreated);
        _customerOrderEmailService.QueueOrder(order.Id, order.OrderStatus == OrderStatus.Paid ? CustomerOrderEmailKind.Paid : CustomerOrderEmailKind.Created);

        await _realtimeNotificationService.NotifyNewOrderAsync(new NewOrderNotificationDto
        {
            NotificationId = notification.Id,
            OrderId = order.Id,
            OrderCode = order.OrderCode,
            StoreRefCode = order.StoreRefCode,
            CustomerName = customerName,
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt
        });
    }

    private async Task TrackOrderSaleAsync(Order order, IEnumerable<StoreFood> foods, Dictionary<long, int> requiredQuantities, List<(long StoreFoodId, int Quantity)> gifts)
    {
        foreach (var food in foods.DistinctBy(x => x.Id))
        {
            var sold = requiredQuantities.GetValueOrDefault(food.Id) + gifts.Where(x => x.StoreFoodId == food.Id).Sum(x => x.Quantity);

            await _inventoryService.TrackAsync(food, InventoryTransactionType.Sale, -sold, order.CreatedBy, order.Id, order.OrderCode);
        }
    }

    private async Task<List<StoreFood>> RestoreFoodQuantitiesAsync(Order order, long actorId)
    {
        var repoOrderItem = _unitOfWork.GetRepository<OrderItem>();
        var repoFood = _unitOfWork.GetRepository<StoreFood>();

        var quantityByFood = await repoOrderItem
            .Query()
            .AsNoTracking()
            .Where(x => x.OrderId == order.Id)
            .GroupBy(x => x.StoreFoodId)
            .Select(g => new { StoreFoodId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToListAsync();

        if (quantityByFood.Count == 0)
            return [];

        var foodIds = quantityByFood.Select(x => x.StoreFoodId).ToList();

        await LockFoodsAsync(foodIds);

        var foods = await repoFood
            .Query()
            .Where(x => foodIds.Contains(x.Id))
            .ToListAsync();

        foreach (var food in foods)
        {
            var returned = quantityByFood.First(x => x.StoreFoodId == food.Id).Quantity;

            food.Quantity += returned;
            repoFood.Update(food);

            await _inventoryService.TrackAsync(food, InventoryTransactionType.CancelReturn, returned, actorId, order.Id, order.OrderCode);
        }

        return foods;
    }

    private async Task BroadcastFoodQuantitiesAsync(string storeRefCode, IEnumerable<StoreFood> foods)
    {
        foreach (var food in foods)
        {
            await _realtimeNotificationService.NotifyFoodQuantityChangedAsync(new FoodQuantityChangedDto
            {
                StoreFoodId = food.Id,
                StoreRefCode = storeRefCode,
                Quantity = food.Quantity
            });
        }
    }

    private async Task<string> GetCustomerDisplayNameAsync(long currentUserId)
    {
        var repoAccount = _unitOfWork.GetRepository<Account>();
        var repoAccountProfile = _unitOfWork.GetRepository<AccountProfile>();

        var account = await repoAccount.FirstOrDefaultAsync(x => x.Id == currentUserId);
        var profile = await repoAccountProfile.FirstOrDefaultAsync(x => x.AccountId == currentUserId);

        return !string.IsNullOrEmpty(profile?.FullName)
            ? profile.FullName
            : account?.Username ?? "Khách hàng";
    }

    private async Task FillOrderItemOptionsAsync(List<OrderItemResponseDto> orderItems)
    {
        if (orderItems == null || !orderItems.Any())
            return;

        var repoOrderItemOption = _unitOfWork.GetRepository<OrderItemOption>();

        var orderItemIds = orderItems
            .Select(x => x.Id)
            .ToList();

        var options = await repoOrderItemOption
            .Query()
            .AsNoTracking()
            .Where(x => orderItemIds.Contains(x.OrderItemId))
            .Select(x => new OrderItemOptionResponseDto
            {
                Id = x.Id,
                OrderItemId = x.OrderItemId,
                OptionGroupId = x.OptionGroupId,
                OptionGroupName = x.OptionGroupName,
                OptionId = x.OptionId,
                OptionName = x.OptionName,
                AdditionalPrice = x.AdditionalPrice
            })
            .ToListAsync();

        foreach (var item in orderItems)
        {
            item.Options = options
                .Where(x => x.OrderItemId == item.Id)
                .ToList();
        }
    }

    public static string GenerateOrderCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        var randomPart = new string(
            Enumerable.Range(0, 4)
                .Select(_ => chars[Random.Shared.Next(chars.Length)])
                .ToArray());

        return $"EMF{DateTimeHelper.VnNow:yyMMdd-HHmmss}-{randomPart}";
    }

    private async Task<byte[]?> TryDownloadImageAsync(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return null;

        try
        {
            return await _httpClient.GetByteArrayAsync(imageUrl);
        }
        catch
        {
            return null;
        }
    }

    private static string GenerateCustomerCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();

        var suffix = new string(
            Enumerable.Range(0, 20)
                .Select(_ => chars[random.Next(chars.Length)])
                .ToArray()
        );

        return $"CUS-{suffix}";
    }

    private async Task<(long? TransactionId, string? Error)> DebitWalletForOrderAsync(long? accountId, long? customerId, decimal amount)
    {
        if (amount <= 0)
            return (null, null);

        var wallet = await _walletService.GetWalletAsync(accountId, customerId, false);
        if (wallet == null || wallet.Balance < amount)
            return (null, "Số dư ví không đủ để thanh toán đơn hàng");

        var transactionId = await _walletService.TryDebitAsync(wallet.Id, amount, null, "Thanh toán đơn hàng");
        return transactionId == null ? (null, "Số dư ví không đủ để thanh toán đơn hàng") : (transactionId, null);
    }

    private async Task AttachWalletTransactionAsync(long? transactionId, Order order)
    {
        if (transactionId == null)
            return;

        var note = $"Thanh toán đơn {order.OrderCode}";
        await _unitOfWork.GetRepository<WalletTransaction>().Query()
            .Where(x => x.Id == transactionId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.OrderId, order.Id).SetProperty(x => x.Note, note));

        await _storeFinanceService.ChangeBalanceAsync(order.StoreRefCode, StoreBalanceTransactionType.WalletOrder, order.TotalAmount, order.Id, $"Khách trả bằng ví đơn {order.OrderCode}", null);
    }

    private static bool IsPaymentMethodAllowed(Store store, string paymentMethod)
        => paymentMethod == "CASH" ? store.AllowCash : paymentMethod != "BANK_TRANSFER" || store.AllowBankTransfer;
}
