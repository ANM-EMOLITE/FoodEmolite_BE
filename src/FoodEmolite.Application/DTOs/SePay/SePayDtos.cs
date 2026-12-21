using FoodEmolite.Domain.Enums;

namespace FoodEmolite.Application.DTOs.SePay;

public class SePayStatusDto
{
    public string? ApiKey { get; set; }
    public bool IsConnected { get; set; }
    public bool HasApiToken { get; set; }
    public DateTime? LastReceivedAt { get; set; }
    /// <summary>Số giao dịch SePay đã báo về trong tháng này.</summary>
    public int MonthlyTransactions { get; set; }
}

public class SePayNotificationDto
{
    public string TransactionId { get; set; } = string.Empty;
    public string? Gateway { get; set; }
    public string? AccountNumber { get; set; }
    public string? Content { get; set; }
    public string? TransferType { get; set; }
    public string? ReferenceCode { get; set; }
    public string? TransactionDate { get; set; }
    public decimal Amount { get; set; }
    public string RawData { get; set; } = string.Empty;
}

public class SaveSePayTokenRequestDto
{
    public string? ApiToken { get; set; }
}

public class SePayTransactionSearchRequest
{
    public SePayTransactionStatus? Status { get; set; }
    public string? Keyword { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class SyncSePayTransactionsRequestDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class SePayTransactionDto
{
    /// <summary>Giao dịch đã nhận qua webhook; null khi chỉ có trên SePay.</summary>
    public long? Id { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
    public string? Gateway { get; set; }
    public string? AccountNumber { get; set; }
    public decimal Amount { get; set; }
    public string? Content { get; set; }
    public string? ReferenceCode { get; set; }
    public SePayTransactionStatus? Status { get; set; }
    public string? Note { get; set; }
    public long? OrderId { get; set; }
    public string? OrderCode { get; set; }
}
