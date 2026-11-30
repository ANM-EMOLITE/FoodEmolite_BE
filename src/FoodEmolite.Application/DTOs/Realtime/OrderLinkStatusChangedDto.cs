namespace FoodEmolite.Application.DTOs.Realtime;

public class OrderLinkStatusChangedDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string StoreRefCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
