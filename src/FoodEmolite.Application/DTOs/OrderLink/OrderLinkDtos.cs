namespace FoodEmolite.Application.DTOs.OrderLink;

public class ExtendOrderLinkRequestDto
{
    public int Minutes { get; set; }
}

public class CreateOrderLinkRequestDto
{
    public string? Name { get; set; }

    public int DurationMinutes { get; set; }
}

public class OrderLinkSearchRequest
{
    public string? Status { get; set; }
}

public class OrderLinkResponseDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string Status { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? PausedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public bool EndedAutomatically { get; set; }
    public string? CreatedByName { get; set; }
    public int OrderCount { get; set; }
}

public class OrderLinkLogDto
{
    public string Action { get; set; } = string.Empty;
    public string ActorType { get; set; } = string.Empty;
    public string? ActorName { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ResolveOrderLinkResponseDto
{
    public string Code { get; set; } = string.Empty;
    public string StoreRefCode { get; set; } = string.Empty;
    public string? StoreName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
