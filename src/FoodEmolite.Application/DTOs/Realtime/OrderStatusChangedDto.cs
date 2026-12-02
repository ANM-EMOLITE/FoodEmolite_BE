using FoodEmolite.Domain.Enums;

namespace FoodEmolite.Application.DTOs.Realtime;

public class OrderStatusChangedDto
{
    public long OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public OrderStatus OrderStatus { get; set; }
    public decimal TotalAmount { get; set; }
}
