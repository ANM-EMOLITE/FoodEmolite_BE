namespace FoodEmolite.Application.DTOs.Email;

public class OrderEmailData
{
    public string CustomerName { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string? StoreAddress { get; set; }
    public string? StorePhone { get; set; }
    public string StoreRefCode { get; set; } = string.Empty;
    public long OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsDelivery { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? DeliveryAddress { get; set; }
    public string? Note { get; set; }
    public string? CancelReason { get; set; }
    public decimal LoyaltyDiscount { get; set; }
    public decimal TotalAmount { get; set; }
    public int PointsEarned { get; set; }
    public List<OrderEmailItem> Items { get; set; } = new();
}

public class OrderEmailItem
{
    public string FoodName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }
}

public class OrderReviewEmailData
{
    public short Rating { get; set; }
    public string? Comment { get; set; }
    public List<string> Reasons { get; set; } = new();
    public int PointsEarned { get; set; }
}
