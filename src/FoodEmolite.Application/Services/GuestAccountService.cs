using FoodEmolite.Application.DTOs.Auth;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace FoodEmolite.Application.Services;

public class GuestAccountService : IGuestAccountService
{
    private const string CustomerRole = "User";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IWalletService _walletService;
    private readonly IActivityLogService _activityLogService;

    public GuestAccountService(IUnitOfWork unitOfWork, IWalletService walletService, IActivityLogService activityLogService)
    {
        _unitOfWork = unitOfWork;
        _walletService = walletService;
        _activityLogService = activityLogService;
    }

    public async Task<BaseResponse<GuestSyncPreviewDto>> PreviewAsync(long accountId, string deviceId)
    {
        var result = new GuestSyncPreviewDto();

        if (string.IsNullOrWhiteSpace(deviceId)
            || !await _unitOfWork.GetRepository<Account>().AnyAsync(x => x.Id == accountId && x.Role == CustomerRole && x.IsActive && !x.IsDeleted))
            return BaseResponse<GuestSyncPreviewDto>.Success(result);

        if (await IsLinkedToOtherDeviceAsync(accountId, deviceId))
            return BaseResponse<GuestSyncPreviewDto>.Success(result);

        var customers = await _unitOfWork.GetRepository<Customer>().Query().AsNoTracking()
            .Where(x => x.DeviceId == deviceId && x.LinkedAccountId == null)
            .OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.CustomerName })
            .ToListAsync();

        if (customers.Count == 0)
            return BaseResponse<GuestSyncPreviewDto>.Success(result);

        var customerIds = customers.Select(x => (long?)x.Id).ToList();
        var wallets = await _unitOfWork.GetRepository<Wallet>().Query().AsNoTracking()
            .Where(x => customerIds.Contains(x.CustomerId))
            .Select(x => new { x.Id, x.Balance })
            .ToListAsync();
        var walletIds = wallets.Select(x => x.Id).ToList();

        result.CustomerName = customers[0].CustomerName;
        result.Balance = wallets.Sum(x => x.Balance);
        result.OrderCount = await _unitOfWork.GetRepository<Order>().Query()
            .CountAsync(x => x.CustomerAccountId == null && customerIds.Contains(x.CustomerId));
        result.NeedsSync = result.OrderCount > 0
            || result.Balance > 0
            || await _unitOfWork.GetRepository<WalletTopupRequest>().AnyAsync(x => walletIds.Contains(x.WalletId));

        if (result.NeedsSync)
        {
            result.AccountBalance = await _unitOfWork.GetRepository<Wallet>().Query()
                .Where(x => x.CustomerAccountId == accountId)
                .SumAsync(x => x.Balance);
            result.AccountOrderCount = await _unitOfWork.GetRepository<Order>().Query()
                .CountAsync(x => x.CustomerAccountId == accountId);
        }

        return BaseResponse<GuestSyncPreviewDto>.Success(result);
    }

    public async Task<BaseResponse<GuestSyncResultDto>> SyncAsync(long accountId, string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return BaseResponse<GuestSyncResultDto>.Fail("Không xác định được thiết bị");

        var account = await _unitOfWork.GetRepository<Account>().Query().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == accountId && x.IsActive && !x.IsDeleted);

        if (account is null || account.Role != CustomerRole)
            return BaseResponse<GuestSyncResultDto>.Fail("Tài khoản không thể đồng bộ dữ liệu khách vãng lai");

        if (await IsLinkedToOtherDeviceAsync(accountId, deviceId))
            return BaseResponse<GuestSyncResultDto>.Fail("Tài khoản đã được đồng bộ với một thiết bị khác, mỗi tài khoản chỉ đồng bộ được 1 thiết bị");

        var repoCustomer = _unitOfWork.GetRepository<Customer>();
        var repoWallet = _unitOfWork.GetRepository<Wallet>();
        var now = DateTimeHelper.VnNow;
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var secretHash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(secret)));

        var claimed = await repoCustomer.Query()
            .Where(x => x.DeviceId == deviceId && x.LinkedAccountId == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.LinkedAccountId, accountId)
                .SetProperty(x => x.LinkedAt, now)
                .SetProperty(x => x.DeviceSecretHash, secretHash)
                .SetProperty(x => x.UpdatedAt, now));

        if (claimed == 0)
            return BaseResponse<GuestSyncResultDto>.Fail("Không có dữ liệu khách vãng lai để đồng bộ");

        var customerIds = await repoCustomer.Query()
            .Where(x => x.DeviceId == deviceId && x.LinkedAccountId == accountId)
            .Select(x => (long?)x.Id)
            .ToListAsync();

        var orderCount = await _unitOfWork.GetRepository<Order>().Query()
            .Where(x => x.CustomerAccountId == null && customerIds.Contains(x.CustomerId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.CustomerAccountId, accountId)
                .SetProperty(x => x.CustomerId, (long?)null)
                .SetProperty(x => x.UpdatedAt, now));

        await _unitOfWork.GetRepository<PaymentVoucher>().Query()
            .Where(x => x.CustomerAccountId == null && customerIds.Contains(x.CustomerId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.CustomerAccountId, accountId)
                .SetProperty(x => x.CustomerId, (long?)null));

        await _unitOfWork.GetRepository<PromotionRedemption>().Query()
            .Where(x => x.CustomerAccountId == null && customerIds.Contains(x.CustomerId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.CustomerAccountId, accountId)
                .SetProperty(x => x.CustomerId, (long?)null));

        await _unitOfWork.GetRepository<LoyaltyTransaction>().Query()
            .Where(x => x.CustomerAccountId == null && customerIds.Contains(x.CustomerId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.CustomerAccountId, accountId)
                .SetProperty(x => x.CustomerId, (long?)null));

        await _unitOfWork.GetRepository<LoyaltyVoucher>().Query()
            .Where(x => x.CustomerAccountId == null && customerIds.Contains(x.CustomerId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.CustomerAccountId, accountId)
                .SetProperty(x => x.CustomerId, (long?)null));

        await _unitOfWork.GetRepository<OrderReview>().Query()
            .Where(x => x.CustomerAccountId == null && customerIds.Contains(x.CustomerId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.CustomerAccountId, accountId)
                .SetProperty(x => x.CustomerId, (long?)null));

        var guestWalletIds = await repoWallet.Query()
            .Where(x => customerIds.Contains(x.CustomerId))
            .OrderBy(x => x.Id)
            .Select(x => x.Id)
            .ToListAsync();

        decimal movedBalance = 0;

        foreach (var guestWalletId in guestWalletIds)
        {
            await repoWallet.Query()
                .Where(x => x.Id == guestWalletId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, now));

            var balance = await repoWallet.Query().Where(x => x.Id == guestWalletId).Select(x => x.Balance).FirstAsync();
            var accountWallet = await _walletService.GetWalletAsync(accountId, null, false);

            movedBalance += balance;

            if (accountWallet is null)
            {
                await repoWallet.Query()
                    .Where(x => x.Id == guestWalletId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.CustomerAccountId, accountId)
                        .SetProperty(x => x.CustomerId, (long?)null));
                continue;
            }

            await repoWallet.Query()
                .Where(x => x.Id == guestWalletId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Balance, 0m));

            await repoWallet.Query()
                .Where(x => x.Id == accountWallet.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Balance, x => x.Balance + balance)
                    .SetProperty(x => x.UpdatedAt, now));

            await _unitOfWork.GetRepository<WalletTopupRequest>().Query()
                .Where(x => x.WalletId == guestWalletId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.WalletId, accountWallet.Id));

            await _unitOfWork.GetRepository<WalletTransaction>().Query()
                .Where(x => x.WalletId == guestWalletId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.WalletId, accountWallet.Id));
        }

        await _activityLogService.LogAsync("Customer", accountId, account.Username, "SYNC_GUEST_ACCOUNT",
            $"Đồng bộ khách vãng lai vào tài khoản: {orderCount} đơn hàng, {movedBalance:N0}đ trong ví", null, "ACCOUNT", accountId);

        return BaseResponse<GuestSyncResultDto>.Success(new GuestSyncResultDto
        {
            DeviceSecret = secret,
            OrderCount = orderCount,
            Balance = movedBalance
        }, "Đã đồng bộ dữ liệu vào tài khoản của bạn");
    }

    private Task<bool> IsLinkedToOtherDeviceAsync(long accountId, string deviceId)
        => _unitOfWork.GetRepository<Customer>().AnyAsync(x => x.LinkedAccountId == accountId && x.DeviceId != deviceId);
}
