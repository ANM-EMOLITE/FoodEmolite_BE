using Microsoft.AspNetCore.Http;

namespace FoodEmolite.Application.DTOs.Review;

public class CreateOrderReviewRequestDto
{
    public long OrderId { get; set; }

    public int Rating { get; set; }

    public List<string> Reasons { get; set; } = new();

    public string? Comment { get; set; }

    public List<IFormFile> Images { get; set; } = new();

    /// <summary>Chỉ dùng cho khách vãng lai.</summary>
    public string? DeviceId { get; set; }
}

public class OrderReviewDto
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public int Rating { get; set; }
    public List<string> Reasons { get; set; } = new();
    public string? Comment { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class OrderReviewSummaryDto
{
    public int TotalReviews { get; set; }
    public decimal AverageRating { get; set; }
    public Dictionary<int, int> RatingCounts { get; set; } = new();
}

public class OrderReviewSearchRequest
{
    public int? Rating { get; set; }
}
