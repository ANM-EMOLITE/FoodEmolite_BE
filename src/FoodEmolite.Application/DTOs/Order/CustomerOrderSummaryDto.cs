namespace FoodEmolite.Application.DTOs.Order;

public class CustomerOrderSummaryDto
{
    public int TotalOrders { get; set; }

    public int PaidOrders { get; set; }

    public int CancelledOrders { get; set; }

    public decimal TotalSpent { get; set; }
}
