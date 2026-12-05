namespace FoodEmolite.Application.DTOs.Notification;

public static class CustomerNotificationTypes
{
    public const string OrderCreated = "ORDER_CREATED";
    public const string OrderCancelled = "ORDER_CANCELLED";
}

public class CustomerNotificationDto
{
    public long Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string StoreRefCode { get; set; } = string.Empty;
    public string? StoreName { get; set; }
    public long? OrderId { get; set; }
    public string? OrderCode { get; set; }
    public decimal? TotalAmount { get; set; }
    public string? Note { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CustomerNotificationListDto
{
    public List<CustomerNotificationDto> Items { get; set; } = [];
    public int UnreadCount { get; set; }
    public int UnreadCancelledCount { get; set; }
    public int TotalRecords { get; set; }
}
