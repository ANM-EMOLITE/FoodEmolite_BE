using FoodEmolite.Domain.Enums;
using FoodEmolite.Application.DTOs.Customer;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICloudinaryService _cloudinaryService;

    public CustomerService(IUnitOfWork unitOfWork, ICloudinaryService cloudinaryService)
    {
        _unitOfWork = unitOfWork;
        _cloudinaryService = cloudinaryService;
    }

    public async Task<BaseTableResponse<CustomerListItemDto>> GetAgentCustomersAsync(long currentUserId, BaseSearchRequest<CustomerSearchRequest> request)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.OwnerAccountId == currentUserId &&
            !x.IsDeleted);

        if (store is null)
        {
            return new BaseTableResponse<CustomerListItemDto>
            {
                Items = [],
                Page = request.Page,
                PageSize = request.PageSize,
                TotalRecords = 0
            };
        }

        var customers = await BuildCustomersAsync(store.RefCode);

        return FilterSortPaginate(customers, request);
    }

    public async Task<BaseResponse<CustomerDetailDto>> GetAgentCustomerDetailAsync(long currentUserId, string refCode, bool isGuest)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<CustomerDetailDto>.Fail("Store not found");

        var orderQuery = _unitOfWork.GetRepository<Order>()
            .Query()
            .AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode);

        var loyaltyQuery = _unitOfWork.GetRepository<LoyaltyTransaction>()
            .Query()
            .AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode);

        var detail = new CustomerDetailDto { RefCode = refCode, IsGuest = isGuest };

        if (isGuest)
        {
            var customer = await _unitOfWork.GetRepository<Customer>().FirstOrDefaultAsync(x => x.RefCode == refCode);

            if (customer is null)
                return BaseResponse<CustomerDetailDto>.Fail("Không tìm thấy khách hàng");

            orderQuery = orderQuery.Where(x => x.CustomerAccountId == null && x.CustomerId == customer.Id);
            loyaltyQuery = loyaltyQuery.Where(x => x.CustomerAccountId == null && x.CustomerId == customer.Id);
            detail.CustomerCode = customer.CustomerCode;
            detail.CustomerName = customer.CustomerName;
        }
        else
        {
            var account = await _unitOfWork.GetRepository<Account>().FirstOrDefaultAsync(x => x.RefCode == refCode);

            if (account is null)
                return BaseResponse<CustomerDetailDto>.Fail("Không tìm thấy khách hàng");

            var profile = await _unitOfWork.GetRepository<AccountProfile>().FirstOrDefaultAsync(x => x.AccountId == account.Id);

            orderQuery = orderQuery.Where(x => x.CustomerAccountId == account.Id);
            loyaltyQuery = loyaltyQuery.Where(x => x.CustomerAccountId == account.Id);
            detail.CustomerName = !string.IsNullOrWhiteSpace(profile?.FullName) ? profile!.FullName : account.Username;
            detail.PhoneNumber = profile?.PhoneNumber;
            detail.Email = account.Email;
            detail.AvatarUrl = !string.IsNullOrWhiteSpace(profile?.AvatarUrl) ? _cloudinaryService.BuildImageUrl(profile!.AvatarUrl!) : null;
            detail.Gender = profile?.Gender;
            detail.DateOfBirth = profile?.DateOfBirth;
            detail.Address = profile?.Address;
        }

        var orders = await orderQuery
            .Select(x => new { x.OrderStatus, x.TotalAmount, x.CreatedAt })
            .ToListAsync();

        if (orders.Count == 0)
            return BaseResponse<CustomerDetailDto>.Fail("Không tìm thấy khách hàng");

        detail.TotalOrders = orders.Count;
        detail.PaidOrders = orders.Count(x => x.OrderStatus == OrderStatus.Paid);
        detail.CancelledOrders = orders.Count(x => x.OrderStatus == OrderStatus.Cancelled || x.OrderStatus == OrderStatus.Refunded);
        detail.TotalSpent = orders.Where(x => x.OrderStatus == OrderStatus.Paid).Sum(x => x.TotalAmount);
        detail.FirstOrderAt = orders.Min(x => x.CreatedAt);
        detail.LastOrderAt = orders.Max(x => x.CreatedAt);
        detail.LoyaltyPoints = await loyaltyQuery.SumAsync(x => x.Points);

        detail.RecentOrders = await orderQuery
            .OrderByDescending(x => x.CreatedAt)
            .Take(10)
            .Select(x => new CustomerRecentOrderDto
            {
                Id = x.Id,
                OrderCode = x.OrderCode,
                TotalAmount = x.TotalAmount,
                OrderStatus = x.OrderStatus,
                OrderType = x.OrderType,
                OrderSource = x.OrderSource,
                Note = x.Note,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();

        return BaseResponse<CustomerDetailDto>.Success(detail);
    }

    private async Task<List<CustomerListItemDto>> BuildCustomersAsync(string? storeRefCode)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoStore = _unitOfWork.GetRepository<Store>();
        var repoAccount = _unitOfWork.GetRepository<Account>();
        var repoProfile = _unitOfWork.GetRepository<AccountProfile>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();
        var repoWallet = _unitOfWork.GetRepository<Wallet>();

        var orderQuery = repoOrder.Query().AsNoTracking();
        var loyaltyQuery = _unitOfWork.GetRepository<LoyaltyTransaction>().Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(storeRefCode))
        {
            orderQuery = orderQuery.Where(x => x.StoreRefCode == storeRefCode);
            loyaltyQuery = loyaltyQuery.Where(x => x.StoreRefCode == storeRefCode);
        }

        var points = await loyaltyQuery
            .GroupBy(x => new { x.StoreRefCode, x.CustomerAccountId, x.CustomerId })
            .Select(g => new { g.Key.StoreRefCode, g.Key.CustomerAccountId, g.Key.CustomerId, Points = g.Sum(x => x.Points) })
            .ToListAsync();

        var orders = await (
            from o in orderQuery
            join s in repoStore.Query().AsNoTracking() on o.StoreRefCode equals s.RefCode
            select new
            {
                o.CustomerAccountId,
                o.CustomerId,
                StoreRefCode = o.StoreRefCode,
                s.StoreName,
                o.TotalAmount,
                o.OrderStatus,
                o.CreatedAt
            }
        ).ToListAsync();

        var result = new List<CustomerListItemDto>();

        // Khách đã đăng ký tài khoản
        var registeredGroups = orders
            .Where(x => x.CustomerAccountId.HasValue)
            .GroupBy(x => new { AccountId = x.CustomerAccountId!.Value, x.StoreRefCode, x.StoreName })
            .ToList();

        if (registeredGroups.Count > 0)
        {
            var accountIds = registeredGroups.Select(g => g.Key.AccountId).Distinct().ToList();

            var accounts = await repoAccount.Query().AsNoTracking()
                .Where(x => accountIds.Contains(x.Id))
                .ToListAsync();

            var profiles = await repoProfile.Query().AsNoTracking()
                .Where(x => accountIds.Contains(x.AccountId))
                .ToListAsync();

            var accountWallets = await repoWallet.Query().AsNoTracking()
                .Where(x => x.CustomerAccountId != null && accountIds.Contains(x.CustomerAccountId.Value))
                .GroupBy(x => x.CustomerAccountId!.Value)
                .Select(g => new { g.Key, Balance = g.Sum(x => x.Balance) })
                .ToDictionaryAsync(x => x.Key, x => x.Balance);

            foreach (var group in registeredGroups)
            {
                var account = accounts.FirstOrDefault(x => x.Id == group.Key.AccountId);
                var profile = profiles.FirstOrDefault(x => x.AccountId == group.Key.AccountId);

                result.Add(new CustomerListItemDto
                {
                    RefCode = account?.RefCode ?? string.Empty,
                    CustomerName = !string.IsNullOrWhiteSpace(profile?.FullName) ? profile!.FullName : (account?.Username ?? "Khách hàng"),
                    PhoneNumber = profile?.PhoneNumber,
                    Email = account?.Email,
                    AvatarUrl = !string.IsNullOrWhiteSpace(profile?.AvatarUrl)
                        ? _cloudinaryService.BuildImageUrl(profile!.AvatarUrl!)
                        : null,
                    IsGuest = false,
                    TotalOrders = group.Count(),
                    TotalSpent = group.Where(x => x.OrderStatus == OrderStatus.Paid).Sum(x => x.TotalAmount),
                    LastOrderAt = group.Max(x => x.CreatedAt),
                    WalletBalance = accountWallets.GetValueOrDefault(group.Key.AccountId),
                    LoyaltyPoints = points.Where(x => x.StoreRefCode == group.Key.StoreRefCode && x.CustomerAccountId == group.Key.AccountId).Sum(x => x.Points),
                    StoreRefCode = group.Key.StoreRefCode,
                    StoreName = group.Key.StoreName
                });
            }
        }

        // Khách vãng lai
        var guestGroups = orders
            .Where(x => !x.CustomerAccountId.HasValue && x.CustomerId.HasValue)
            .GroupBy(x => new { CustomerId = x.CustomerId!.Value, x.StoreRefCode, x.StoreName })
            .ToList();

        if (guestGroups.Count > 0)
        {
            var customerIds = guestGroups.Select(g => g.Key.CustomerId).Distinct().ToList();

            var customers = await repoCustomer.Query().AsNoTracking()
                .Where(x => customerIds.Contains(x.Id))
                .ToListAsync();

            var guestWallets = await repoWallet.Query().AsNoTracking()
                .Where(x => x.CustomerAccountId == null && x.CustomerId != null && customerIds.Contains(x.CustomerId.Value))
                .GroupBy(x => x.CustomerId!.Value)
                .Select(g => new { g.Key, Balance = g.Sum(x => x.Balance) })
                .ToDictionaryAsync(x => x.Key, x => x.Balance);

            foreach (var group in guestGroups)
            {
                var customer = customers.FirstOrDefault(x => x.Id == group.Key.CustomerId);

                result.Add(new CustomerListItemDto
                {
                    RefCode = customer?.RefCode ?? string.Empty,
                    CustomerName = customer?.CustomerName ?? "Khách vãng lai",
                    PhoneNumber = null,
                    Email = null,
                    AvatarUrl = null,
                    IsGuest = true,
                    TotalOrders = group.Count(),
                    TotalSpent = group.Where(x => x.OrderStatus == OrderStatus.Paid).Sum(x => x.TotalAmount),
                    LastOrderAt = group.Max(x => x.CreatedAt),
                    WalletBalance = guestWallets.GetValueOrDefault(group.Key.CustomerId),
                    LoyaltyPoints = points.Where(x => x.StoreRefCode == group.Key.StoreRefCode && x.CustomerAccountId == null && x.CustomerId == group.Key.CustomerId).Sum(x => x.Points),
                    StoreRefCode = group.Key.StoreRefCode,
                    StoreName = group.Key.StoreName
                });
            }
        }

        return result;
    }

    private static BaseTableResponse<CustomerListItemDto> FilterSortPaginate(
        List<CustomerListItemDto> customers,
        BaseSearchRequest<CustomerSearchRequest> request)
    {
        IEnumerable<CustomerListItemDto> filtered = customers;

        var keyword = request.SearchParams?.Keyword?.Trim();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lowerKeyword = keyword.ToLower();

            filtered = filtered.Where(x =>
                x.CustomerName.ToLower().Contains(lowerKeyword) ||
                (x.PhoneNumber != null && x.PhoneNumber.Contains(lowerKeyword)) ||
                (x.Email != null && x.Email.ToLower().Contains(lowerKeyword)));
        }

        var search = request.SearchParams;

        if (search?.IsGuest.HasValue == true)
            filtered = filtered.Where(x => x.IsGuest == search.IsGuest.Value);

        if (search?.FromDate.HasValue == true)
            filtered = filtered.Where(x => x.LastOrderAt >= search.FromDate.Value.Date);

        if (search?.ToDate.HasValue == true)
            filtered = filtered.Where(x => x.LastOrderAt < search.ToDate.Value.Date.AddDays(1));

        filtered = request.SortBy?.ToLower() switch
        {
            "totalorders" => request.Asc
                ? filtered.OrderBy(x => x.TotalOrders)
                : filtered.OrderByDescending(x => x.TotalOrders),

            "customername" => request.Asc
                ? filtered.OrderBy(x => x.CustomerName)
                : filtered.OrderByDescending(x => x.CustomerName),

            "lastorderat" => request.Asc
                ? filtered.OrderBy(x => x.LastOrderAt)
                : filtered.OrderByDescending(x => x.LastOrderAt),

            "loyaltypoints" => request.Asc
                ? filtered.OrderBy(x => x.LoyaltyPoints)
                : filtered.OrderByDescending(x => x.LoyaltyPoints),

            "walletbalance" => request.Asc
                ? filtered.OrderBy(x => x.WalletBalance)
                : filtered.OrderByDescending(x => x.WalletBalance),

            _ => request.Asc
                ? filtered.OrderBy(x => x.TotalSpent)
                : filtered.OrderByDescending(x => x.TotalSpent)
        };

        var materialized = filtered.ToList();
        var totalRecords = materialized.Count;

        var pageItems = materialized
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return new BaseTableResponse<CustomerListItemDto>
        {
            Items = pageItems,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalRecords = totalRecords
        };
    }
}
