using FoodEmolite.Application.DTOs.Wallet;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace FoodEmolite.Application.Services;

public class WalletService : IWalletService
{
    public const string KeyTopupBankCode = "TOPUP_BANK_CODE";
    public const string KeyTopupBankName = "TOPUP_BANK_NAME";
    public const string KeyTopupAccountNumber = "TOPUP_ACCOUNT_NUMBER";
    public const string KeyTopupAccountName = "TOPUP_ACCOUNT_NAME";
    public const string KeyRefundToWalletByDefault = "REFUND_TO_WALLET_BY_DEFAULT";
    public const string KeyStoreNegativeLimit = "STORE_NEGATIVE_LIMIT";

    private const decimal DefaultStoreNegativeLimit = 500_000;

    private const decimal MinTopupAmount = 10_000;
    private const decimal MaxTopupAmount = 50_000_000;
    private const int MaxPendingTopups = 5;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IActivityLogService _activityLogService;

    public WalletService(IUnitOfWork unitOfWork, IActivityLogService activityLogService)
    {
        _unitOfWork = unitOfWork;
        _activityLogService = activityLogService;
    }

    public async Task<BaseResponse<WalletSummaryDto>> GetMyWalletAsync(long? accountId, string? deviceId)
    {
        if (accountId == null && string.IsNullOrWhiteSpace(deviceId))
            return BaseResponse<WalletSummaryDto>.Fail("Không xác định được khách hàng");

        var wallet = await ResolveWalletAsync(accountId, deviceId, false, null);
        var result = new WalletSummaryDto { IsGuest = accountId == null };

        if (wallet == null)
            return BaseResponse<WalletSummaryDto>.Success(result);

        var settings = await LoadSettingsAsync();

        result.Balance = wallet.Balance;
        result.Topups = (await _unitOfWork.GetRepository<WalletTopupRequest>().Query().AsNoTracking()
                .Where(x => x.WalletId == wallet.Id)
                .OrderByDescending(x => x.Id)
                .Take(20)
                .ToListAsync())
            .Select(x => ToTopupDto(x, settings))
            .ToList();

        var repoOrder = _unitOfWork.GetRepository<Order>();
        result.Transactions = await (
                from t in _unitOfWork.GetRepository<WalletTransaction>().Query().AsNoTracking()
                where t.WalletId == wallet.Id
                orderby t.Id descending
                select new WalletTransactionDto
                {
                    Type = t.Type,
                    Amount = t.Amount,
                    BalanceAfter = t.BalanceAfter,
                    OrderCode = repoOrder.Query().Where(o => o.Id == t.OrderId).Select(o => o.OrderCode).FirstOrDefault(),
                    Note = t.Note,
                    CreatedAt = t.CreatedAt
                })
            .Take(20)
            .ToListAsync();

        return BaseResponse<WalletSummaryDto>.Success(result);
    }

    public async Task<BaseResponse<WalletTopupDto>> CreateTopupAsync(long? accountId, CreateWalletTopupRequestDto request)
    {
        if (accountId == null && string.IsNullOrWhiteSpace(request.DeviceId))
            return BaseResponse<WalletTopupDto>.Fail("Không xác định được khách hàng");

        if (request.Amount < MinTopupAmount || request.Amount > MaxTopupAmount || request.Amount % 1000 != 0)
            return BaseResponse<WalletTopupDto>.Fail("Số tiền nạp phải từ 10.000đ đến 50.000.000đ và chia hết cho 1.000đ");

        var settings = await LoadSettingsAsync();
        if (string.IsNullOrWhiteSpace(settings.TopupBankCode) || string.IsNullOrWhiteSpace(settings.TopupAccountNumber))
            return BaseResponse<WalletTopupDto>.Fail("Hệ thống chưa cấu hình tài khoản nhận nạp ví, vui lòng thử lại sau");

        var wallet = await ResolveWalletAsync(accountId, request.DeviceId, true, request.CustomerName);
        var repoTopup = _unitOfWork.GetRepository<WalletTopupRequest>();

        var pendingCount = await repoTopup.Query().CountAsync(x => x.WalletId == wallet!.Id && x.Status == WalletTopupStatus.Pending);
        if (pendingCount >= MaxPendingTopups)
            return BaseResponse<WalletTopupDto>.Fail("Bạn đang có quá nhiều yêu cầu nạp chờ duyệt, vui lòng huỷ bớt hoặc chờ admin duyệt");

        string code;
        do
        {
            code = "VI" + RandomCode(8);
        } while (await repoTopup.AnyAsync(x => x.Code == code));

        var topup = new WalletTopupRequest
        {
            WalletId = wallet!.Id,
            Code = code,
            Amount = request.Amount,
            Status = WalletTopupStatus.Pending,
            CreatedAt = DateTimeHelper.VnNow
        };

        await repoTopup.AddAsync(topup);
        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<WalletTopupDto>.Success(ToTopupDto(topup, settings));
    }

    public async Task<BaseResponse<WalletTopupDto>> GetTopupAsync(long? accountId, string? deviceId, string code)
    {
        var wallet = await ResolveWalletAsync(accountId, deviceId, false, null);
        if (wallet == null)
            return BaseResponse<WalletTopupDto>.Fail("Không tìm thấy yêu cầu nạp");

        var topup = await _unitOfWork.GetRepository<WalletTopupRequest>().Query().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code == code && x.WalletId == wallet.Id);

        if (topup == null)
            return BaseResponse<WalletTopupDto>.Fail("Không tìm thấy yêu cầu nạp");

        return BaseResponse<WalletTopupDto>.Success(ToTopupDto(topup, await LoadSettingsAsync()));
    }

    public async Task<BaseResponse<string>> CancelTopupAsync(long? accountId, string? deviceId, string code)
    {
        var wallet = await ResolveWalletAsync(accountId, deviceId, false, null);
        if (wallet == null)
            return BaseResponse<string>.Fail("Không tìm thấy yêu cầu nạp");

        var affected = await _unitOfWork.GetRepository<WalletTopupRequest>().Query()
            .Where(x => x.Code == code && x.WalletId == wallet.Id && x.Status == WalletTopupStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, WalletTopupStatus.Cancelled)
                .SetProperty(x => x.ProcessedAt, DateTimeHelper.VnNow)
                .SetProperty(x => x.UpdatedAt, DateTimeHelper.VnNow));

        return affected == 0
            ? BaseResponse<string>.Fail("Yêu cầu nạp không còn ở trạng thái chờ duyệt")
            : BaseResponse<string>.Success(code, "Đã huỷ yêu cầu nạp");
    }

    public async Task<BaseTableResponse<AdminWalletTopupDto>> SearchTopupsAsync(BaseSearchRequest<AdminWalletTopupSearchRequest> request)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;
        var status = request.SearchParams?.Status;
        var keyword = request.SearchParams?.Keyword?.Trim();

        var repoAccount = _unitOfWork.GetRepository<Account>();
        var repoProfile = _unitOfWork.GetRepository<AccountProfile>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        var query =
            from t in _unitOfWork.GetRepository<WalletTopupRequest>().Query().AsNoTracking()
            join w in _unitOfWork.GetRepository<Wallet>().Query().AsNoTracking() on t.WalletId equals w.Id
            select new AdminWalletTopupDto
            {
                Id = t.Id,
                Code = t.Code,
                Amount = t.Amount,
                Status = t.Status,
                CreatedAt = t.CreatedAt,
                ProcessedAt = t.ProcessedAt,
                ProcessedNote = t.ProcessedNote,
                IsGuest = w.CustomerAccountId == null,
                Balance = w.Balance,
                Email = repoAccount.Query().Where(a => a.Id == w.CustomerAccountId).Select(a => a.Email).FirstOrDefault(),
                CustomerName = w.CustomerAccountId != null
                    ? repoProfile.Query().Where(p => p.AccountId == w.CustomerAccountId).Select(p => p.FullName).FirstOrDefault()
                    : repoCustomer.Query().Where(c => c.Id == w.CustomerId).Select(c => c.CustomerName).FirstOrDefault()
            };

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lower = keyword.ToLower();
            query = query.Where(x =>
                x.Code.ToLower().Contains(lower) ||
                (x.CustomerName != null && x.CustomerName.ToLower().Contains(lower)) ||
                (x.Email != null && x.Email.ToLower().Contains(lower)));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.Status == WalletTopupStatus.Pending ? 0 : 1)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new BaseTableResponse<AdminWalletTopupDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalRecords = total
        };
    }

    public async Task<BaseResponse<string>> ApproveTopupAsync(long id)
    {
        var repoTopup = _unitOfWork.GetRepository<WalletTopupRequest>();
        var topup = await repoTopup.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (topup == null)
            return BaseResponse<string>.Fail("Không tìm thấy yêu cầu nạp");

        var now = DateTimeHelper.VnNow;
        var affected = await repoTopup.Query()
            .Where(x => x.Id == id && x.Status == WalletTopupStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, WalletTopupStatus.Approved)
                .SetProperty(x => x.ProcessedAt, now)
                .SetProperty(x => x.UpdatedAt, now));

        if (affected == 0)
            return BaseResponse<string>.Fail("Yêu cầu nạp không còn ở trạng thái chờ duyệt");

        // Ví khách vãng lai có thể vừa được đồng bộ sang tài khoản thật → cộng vào ví tài khoản.
        var walletId = await repoTopup.Query().Where(x => x.Id == id).Select(x => x.WalletId).FirstAsync();
        var linkedAccountId = await (
                from w in _unitOfWork.GetRepository<Wallet>().Query()
                join c in _unitOfWork.GetRepository<Customer>().Query() on w.CustomerId equals c.Id
                where w.Id == walletId
                select c.LinkedAccountId)
            .FirstOrDefaultAsync();

        if (linkedAccountId != null)
            walletId = (await GetWalletAsync(linkedAccountId, null, true))!.Id;

        await CreditAsync(walletId, WalletTransactionType.Topup,topup.Amount, null, topup.Id, $"Nạp ví {topup.Code}");
        await _activityLogService.LogAsync("ADMIN", null, "Admin", "APPROVE_WALLET_TOPUP",
            $"Duyệt nạp ví {topup.Code}: {topup.Amount:N0}đ", null, "WALLET_TOPUP", topup.Id);

        return BaseResponse<string>.Success(topup.Code, "Đã duyệt và cộng tiền vào ví");
    }

    public async Task<BaseResponse<string>> RejectTopupAsync(long id, string? note)
    {
        var repoTopup = _unitOfWork.GetRepository<WalletTopupRequest>();
        var now = DateTimeHelper.VnNow;
        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        var affected = await repoTopup.Query()
            .Where(x => x.Id == id && x.Status == WalletTopupStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, WalletTopupStatus.Rejected)
                .SetProperty(x => x.ProcessedAt, now)
                .SetProperty(x => x.ProcessedNote, trimmedNote)
                .SetProperty(x => x.UpdatedAt, now));

        if (affected == 0)
            return BaseResponse<string>.Fail("Yêu cầu nạp không tồn tại hoặc không còn chờ duyệt");

        var code = await repoTopup.Query().Where(x => x.Id == id).Select(x => x.Code).FirstAsync();
        await _activityLogService.LogAsync("ADMIN", null, "Admin", "REJECT_WALLET_TOPUP",
            $"Từ chối nạp ví {code}" + (trimmedNote != null ? $": {trimmedNote}" : ""), null, "WALLET_TOPUP", id);

        return BaseResponse<string>.Success(code, "Đã từ chối yêu cầu nạp");
    }

    public async Task<BaseResponse<SystemSettingsDto>> GetSettingsAsync()
        => BaseResponse<SystemSettingsDto>.Success(await LoadSettingsAsync());

    public async Task<BaseResponse<string>> UpdateSettingsAsync(SystemSettingsDto request)
    {
        var values = new Dictionary<string, string?>
        {
            [KeyTopupBankCode] = request.TopupBankCode?.Trim(),
            [KeyTopupBankName] = request.TopupBankName?.Trim(),
            [KeyTopupAccountNumber] = request.TopupAccountNumber?.Trim(),
            [KeyTopupAccountName] = request.TopupAccountName?.Trim().ToUpperInvariant(),
            [KeyRefundToWalletByDefault] = request.RefundToWalletByDefault ? "true" : "false"
        };

        if (request.StoreNegativeLimit < 0)
            return BaseResponse<string>.Fail("Hạn mức âm không được nhỏ hơn 0");

        if (request.StoreNegativeLimit != null)
            values[KeyStoreNegativeLimit] = request.StoreNegativeLimit.Value.ToString(CultureInfo.InvariantCulture);

        var repo = _unitOfWork.GetRepository<SystemSetting>();
        var keys = values.Keys.ToList();
        var existing = await repo.Query().Where(x => keys.Contains(x.Key)).ToListAsync();
        var now = DateTimeHelper.VnNow;

        foreach (var (key, value) in values)
        {
            var setting = existing.FirstOrDefault(x => x.Key == key);
            if (setting == null)
            {
                await repo.AddAsync(new SystemSetting { Key = key, Value = value, CreatedAt = now });
            }
            else if (setting.Value != value)
            {
                setting.Value = value;
                setting.UpdatedAt = now;
                repo.Update(setting);
            }
        }

        await _unitOfWork.SaveChangesAsync();
        await _activityLogService.LogAsync("ADMIN", null, "Admin", "UPDATE_SYSTEM_SETTINGS", "Cập nhật cấu hình hệ thống");

        return BaseResponse<string>.Success("OK", "Đã lưu cấu hình");
    }

    public async Task<Wallet?> GetWalletAsync(long? accountId, long? customerId, bool create)
    {
        if (accountId == null && customerId == null)
            return null;

        var repo = _unitOfWork.GetRepository<Wallet>();
        var wallet = accountId != null
            ? await repo.Query().AsNoTracking().FirstOrDefaultAsync(x => x.CustomerAccountId == accountId)
            : await repo.Query().AsNoTracking().FirstOrDefaultAsync(x => x.CustomerId == customerId);

        if (wallet != null || !create)
            return wallet;

        wallet = new Wallet
        {
            CustomerAccountId = accountId,
            CustomerId = accountId == null ? customerId : null,
            Balance = 0,
            CreatedAt = DateTimeHelper.VnNow
        };

        await repo.AddAsync(wallet);
        await _unitOfWork.SaveChangesAsync();
        return wallet;
    }

    public async Task CreditAsync(long walletId, WalletTransactionType type, decimal amount, long? orderId, long? topupRequestId, string? note)
    {
        var repoWallet = _unitOfWork.GetRepository<Wallet>();
        var now = DateTimeHelper.VnNow;

        await repoWallet.Query()
            .Where(x => x.Id == walletId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Balance, x => x.Balance + amount)
                .SetProperty(x => x.UpdatedAt, now));

        await AddTransactionAsync(walletId, type, amount, orderId, topupRequestId, note);
    }

    public async Task<long?> TryDebitAsync(long walletId, decimal amount, long? orderId, string? note, WalletTransactionType type = WalletTransactionType.Payment)
    {
        var repoWallet = _unitOfWork.GetRepository<Wallet>();
        var now = DateTimeHelper.VnNow;

        var affected = await repoWallet.Query()
            .Where(x => x.Id == walletId && x.Balance >= amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Balance, x => x.Balance - amount)
                .SetProperty(x => x.UpdatedAt, now));

        if (affected == 0)
            return null;

        return await AddTransactionAsync(walletId, type, -amount, orderId, null, note);
    }

    private async Task<long> AddTransactionAsync(long walletId, WalletTransactionType type, decimal amount, long? orderId, long? topupRequestId, string? note)
    {
        var balanceAfter = await _unitOfWork.GetRepository<Wallet>().Query().AsNoTracking()
            .Where(x => x.Id == walletId)
            .Select(x => x.Balance)
            .FirstAsync();

        var transaction = new WalletTransaction
        {
            WalletId = walletId,
            Type = type,
            Amount = amount,
            BalanceAfter = balanceAfter,
            OrderId = orderId,
            TopupRequestId = topupRequestId,
            Note = note,
            CreatedAt = DateTimeHelper.VnNow
        };

        await _unitOfWork.GetRepository<WalletTransaction>().AddAsync(transaction);
        await _unitOfWork.SaveChangesAsync();
        return transaction.Id;
    }

    private async Task<Wallet?> ResolveWalletAsync(long? accountId, string? deviceId, bool create, string? customerName)
    {
        if (accountId != null)
            return await GetWalletAsync(accountId, null, create);

        if (string.IsNullOrWhiteSpace(deviceId))
            return null;

        var repoCustomer = _unitOfWork.GetRepository<Customer>();
        var customer = await repoCustomer.Query().AsNoTracking()
            .Where(x => x.DeviceId == deviceId && x.LinkedAccountId == null)
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync();

        if (customer == null)
        {
            if (!create)
                return null;

            customer = new Customer
            {
                RefCode = Guid.NewGuid().ToString(),
                CustomerCode = "CUS-" + RandomCode(20),
                CustomerName = string.IsNullOrWhiteSpace(customerName) ? "Khách vãng lai" : customerName.Trim(),
                DeviceId = deviceId,
                CreatedAt = DateTimeHelper.VnNow
            };

            await repoCustomer.AddAsync(customer);
            await _unitOfWork.SaveChangesAsync();
        }

        return await GetWalletAsync(null, customer.Id, create);
    }

    private async Task<SystemSettingsDto> LoadSettingsAsync()
    {
        var map = await _unitOfWork.GetRepository<SystemSetting>().Query().AsNoTracking()
            .ToDictionaryAsync(x => x.Key, x => x.Value);

        return new SystemSettingsDto
        {
            TopupBankCode = map.GetValueOrDefault(KeyTopupBankCode),
            TopupBankName = map.GetValueOrDefault(KeyTopupBankName),
            TopupAccountNumber = map.GetValueOrDefault(KeyTopupAccountNumber),
            TopupAccountName = map.GetValueOrDefault(KeyTopupAccountName),
            RefundToWalletByDefault = map.GetValueOrDefault(KeyRefundToWalletByDefault) != "false",
            StoreNegativeLimit = decimal.TryParse(map.GetValueOrDefault(KeyStoreNegativeLimit), NumberStyles.Number, CultureInfo.InvariantCulture, out var limit) ? limit : DefaultStoreNegativeLimit
        };
    }

    private static WalletTopupDto ToTopupDto(WalletTopupRequest x, SystemSettingsDto settings) => new()
    {
        Id = x.Id,
        Code = x.Code,
        Amount = x.Amount,
        Status = x.Status,
        CreatedAt = x.CreatedAt,
        ProcessedAt = x.ProcessedAt,
        ProcessedNote = x.ProcessedNote,
        BankCode = settings.TopupBankCode,
        BankName = settings.TopupBankName,
        AccountNumber = settings.TopupAccountNumber,
        AccountName = settings.TopupAccountName
    };

    private static string RandomCode(int length)
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        return new string(Enumerable.Range(0, length).Select(_ => chars[Random.Shared.Next(chars.Length)]).ToArray());
    }
}
