namespace FoodEmolite.Application.DTOs.Loyalty;

public class LoyaltySettingDto
{
    public bool IsEnabled { get; set; }
    public int OrderPoints { get; set; }
    public int ReviewPoints { get; set; }
    public int ReviewImagePoints { get; set; }
}

public class SaveLoyaltyRewardRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string RewardType { get; set; } = string.Empty;
    public int PointsCost { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? MaxItemPrice { get; set; }
    public int? BuyQuantity { get; set; }
    public int? GetQuantity { get; set; }
    public List<long> StoreFoodIds { get; set; } = new();
    public bool IsActive { get; set; } = true;
}

public class LoyaltyRewardDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RewardType { get; set; } = string.Empty;
    public int PointsCost { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? MaxItemPrice { get; set; }
    public int? BuyQuantity { get; set; }
    public int? GetQuantity { get; set; }
    public List<long> StoreFoodIds { get; set; } = new();
    public List<string> StoreFoodNames { get; set; } = new();
    public bool IsActive { get; set; }
}

public class LoyaltyVoucherDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RewardType { get; set; } = string.Empty;
    public int PointsCost { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? MaxItemPrice { get; set; }
    public int? BuyQuantity { get; set; }
    public int? GetQuantity { get; set; }
    public List<long> StoreFoodIds { get; set; } = new();
    public List<string> StoreFoodNames { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class LoyaltyTransactionDto
{
    public long Id { get; set; }
    public int Points { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CustomerLoyaltyDto
{
    public bool IsEnabled { get; set; }
    public int Points { get; set; }
    public int OrderPoints { get; set; }
    public int ReviewPoints { get; set; }
    public int ReviewImagePoints { get; set; }
    public List<LoyaltyRewardDto> Rewards { get; set; } = new();
    public List<LoyaltyVoucherDto> Vouchers { get; set; } = new();
    public List<LoyaltyTransactionDto> Transactions { get; set; } = new();
}

public class RedeemLoyaltyRewardRequestDto
{
    public string StoreRefCode { get; set; } = string.Empty;
    public long RewardId { get; set; }
    public string? DeviceId { get; set; }
}

public class LoyaltyCartLine
{
    public LoyaltyCartLine(long storeFoodId, int quantity, decimal lineTotal)
    {
        StoreFoodId = storeFoodId;
        Quantity = quantity;
        LineTotal = lineTotal;
    }

    public long StoreFoodId { get; }
    public int Quantity { get; }
    public decimal LineTotal { get; }
}
