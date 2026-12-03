namespace FoodEmolite.Application.DTOs.Order;

/// <summary>Số liệu bị ảnh hưởng nếu đại lý huỷ đơn — FE dùng để hiện cảnh báo trước khi xác nhận.</summary>
public class CancelOrderImpactDto
{
    public string OrderCode { get; set; } = string.Empty;
    public bool IsPaid { get; set; }
    public string? PaymentMethod { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal CostAmount { get; set; }
    public decimal ProfitAmount { get; set; }
    public int RestockQuantity { get; set; }
    public int RestockFoodCount { get; set; }
    public List<string> PromotionNames { get; set; } = new();
    public string? CustomerName { get; set; }
    public bool CanRefundToWallet { get; set; }
    public bool RefundToWalletDefault { get; set; }
    public string? RefundToWalletBlockedReason { get; set; }
}
