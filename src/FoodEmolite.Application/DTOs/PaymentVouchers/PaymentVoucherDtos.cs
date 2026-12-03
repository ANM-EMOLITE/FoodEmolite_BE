using FoodEmolite.Domain.Enums;

namespace FoodEmolite.Application.DTOs.PaymentVouchers;

public class CreatePaymentVoucherRequestDto
{
    public string CustomerRefCode { get; set; } = string.Empty;
    public bool IsGuest { get; set; }
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public long? OrderId { get; set; }
}

public class PaymentVoucherSearchRequest
{
    public PaymentVoucherType? Type { get; set; }
    public PaymentVoucherStatus? Status { get; set; }
    public string? Keyword { get; set; }
}

public class PaymentVoucherDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public PaymentVoucherType Type { get; set; }
    public PaymentVoucherStatus Status { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public long? OrderId { get; set; }
    public string? OrderCode { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}
