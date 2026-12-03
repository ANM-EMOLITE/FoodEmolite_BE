using FoodEmolite.Domain.Enums;

namespace FoodEmolite.Application.DTOs.Wallet;

public class WalletSummaryDto
{
    public decimal Balance { get; set; }
    public bool IsGuest { get; set; }
    public List<WalletTopupDto> Topups { get; set; } = new();
    public List<WalletTransactionDto> Transactions { get; set; } = new();
}

public class WalletTopupDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public WalletTopupStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ProcessedNote { get; set; }

    /// <summary>Tài khoản hệ thống nhận tiền nạp — FE dựng mã VietQR từ đây.</summary>
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? AccountNumber { get; set; }
    public string? AccountName { get; set; }
}

public class WalletTransactionDto
{
    public WalletTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? OrderCode { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateWalletTopupRequestDto
{
    public decimal Amount { get; set; }

    /// <summary>Khách vãng lai: định danh ví theo thiết bị.</summary>
    public string? DeviceId { get; set; }

    /// <summary>Khách vãng lai chưa từng đặt đơn: tên để tạo hồ sơ khách.</summary>
    public string? CustomerName { get; set; }
}

public class AdminWalletTopupSearchRequest
{
    public WalletTopupStatus? Status { get; set; }
    public string? Keyword { get; set; }
}

public class AdminWalletTopupDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public WalletTopupStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ProcessedNote { get; set; }
    public string? CustomerName { get; set; }
    public bool IsGuest { get; set; }
    public string? Email { get; set; }
    public decimal Balance { get; set; }
}

public class RejectWalletTopupRequestDto
{
    public string? Note { get; set; }
}

public class SystemSettingsDto
{
    public string? TopupBankCode { get; set; }
    public string? TopupBankName { get; set; }
    public string? TopupAccountNumber { get; set; }
    public string? TopupAccountName { get; set; }
    public bool RefundToWalletByDefault { get; set; } = true;

    /// <summary>Số dư cửa hàng được âm tối đa khi hoàn tiền vào ví khách; null = giữ nguyên giá trị đang lưu.</summary>
    public decimal? StoreNegativeLimit { get; set; }
}
