using FoodEmolite.Application.DTOs.Wallet;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IWalletService
{
    Task<BaseResponse<WalletSummaryDto>> GetMyWalletAsync(long? accountId, string? deviceId);

    Task<BaseResponse<WalletTopupDto>> CreateTopupAsync(long? accountId, CreateWalletTopupRequestDto request);

    Task<BaseResponse<WalletTopupDto>> GetTopupAsync(long? accountId, string? deviceId, string code);

    Task<BaseResponse<string>> CancelTopupAsync(long? accountId, string? deviceId, string code);

    Task<BaseTableResponse<AdminWalletTopupDto>> SearchTopupsAsync(BaseSearchRequest<AdminWalletTopupSearchRequest> request);

    Task<BaseResponse<string>> ApproveTopupAsync(long id);

    Task<BaseResponse<string>> RejectTopupAsync(long id, string? note);

    Task<BaseResponse<SystemSettingsDto>> GetSettingsAsync();

    Task<BaseResponse<string>> UpdateSettingsAsync(SystemSettingsDto request);

    /// <summary>Ví của tài khoản (ưu tiên) hoặc khách vãng lai; null nếu chưa có và create = false.</summary>
    Task<Wallet?> GetWalletAsync(long? accountId, long? customerId, bool create);

    /// <summary>Cộng tiền nguyên tử vào ví + ghi lịch sử.</summary>
    Task CreditAsync(long walletId, WalletTransactionType type, decimal amount, long? orderId, long? topupRequestId, string? note);

    /// <summary>Trừ tiền nguyên tử nếu đủ số dư; trả id giao dịch, null nếu không đủ.</summary>
    Task<long?> TryDebitAsync(long walletId, decimal amount, long? orderId, string? note, WalletTransactionType type = WalletTransactionType.Payment);
}
