namespace FoodEmolite.Application.DTOs.Order;

public class WalletChargeInfoDto
{
    public decimal WalletBalance { get; set; }
    public decimal RefundedRemaining { get; set; }
    public decimal MaxAmount { get; set; }
    public List<WalletChargeOrderDto> Orders { get; set; } = [];
}

public class WalletChargeOrderDto
{
    public long Id { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> Items { get; set; } = [];
}

public class WalletChargeRequestDto
{
    public long OrderId { get; set; }
}
