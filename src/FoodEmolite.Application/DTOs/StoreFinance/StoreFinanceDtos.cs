using FoodEmolite.Domain.Enums;

namespace FoodEmolite.Application.DTOs.StoreFinance;

public class StoreBalanceTransactionDto
{
    public long Id { get; set; }
    public StoreBalanceTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public long? OrderId { get; set; }
    public string? OrderCode { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class StoreBalanceSummaryDto
{
    public decimal Balance { get; set; }
    public decimal TotalWalletOrders { get; set; }
    public decimal TotalWalletRefunds { get; set; }
    public decimal TotalSettled { get; set; }
    public decimal TotalCollected { get; set; }
    public DateTime? LastSettledAt { get; set; }
}

public class StoreBalanceTransactionSearchRequest
{
    public StoreBalanceTransactionType? Type { get; set; }
    public string? StoreRefCode { get; set; }
}

public class AdminStoreBalanceSearchRequest
{
    public string? Keyword { get; set; }
    /// <summary>true: hệ thống đang nợ cửa hàng (số dư dương); false: cửa hàng đang nợ hệ thống (số dư âm).</summary>
    public bool? OnlyPositive { get; set; }
}

public class AdminStoreBalanceDto
{
    public string StoreRefCode { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string? OwnerName { get; set; }
    public decimal Balance { get; set; }
    public DateTime? LastSettledAt { get; set; }
    public string? BankName { get; set; }
    public string? BankCode { get; set; }
    public string? AccountNumber { get; set; }
    public string? AccountHolderName { get; set; }
}

public class SettleStoreBalanceRequestDto
{
    public decimal Amount { get; set; }
    public string? Note { get; set; }
}

public class OrderDebtSearchRequest
{
    public OrderDebtType? Type { get; set; }
    public OrderDebtStatus? Status { get; set; }
    public string? Keyword { get; set; }
}

public class OrderDebtDto
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string? PaymentMethod { get; set; }
    public OrderDebtType Type { get; set; }
    public OrderDebtStatus Status { get; set; }
    public decimal Amount { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public bool CanRefundToWallet { get; set; }
    public OrderDebtResolveMethod? ResolveMethod { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class OrderDebtSummaryDto
{
    public int StoreOwesCount { get; set; }
    public decimal StoreOwesAmount { get; set; }
    public int CustomerOwesCount { get; set; }
    public decimal CustomerOwesAmount { get; set; }
}

public class ResolveStoreDebtRequestDto
{
    public bool RefundToWallet { get; set; }
    public string? Note { get; set; }
}
