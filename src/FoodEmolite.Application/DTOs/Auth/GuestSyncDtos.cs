namespace FoodEmolite.Application.DTOs.Auth
{
    public class GuestSyncRequestDto
    {
        public string DeviceId { get; set; } = string.Empty;
    }

    public class GuestSyncPreviewDto
    {
        public bool NeedsSync { get; set; }
        public string? CustomerName { get; set; }
        public decimal Balance { get; set; }
        public int OrderCount { get; set; }
        public decimal AccountBalance { get; set; }
        public int AccountOrderCount { get; set; }
    }

    public class GuestSyncResultDto
    {
        public string DeviceSecret { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal Balance { get; set; }
    }

    public class DeviceLoginRequestDto
    {
        public string DeviceId { get; set; } = string.Empty;
        public string DeviceSecret { get; set; } = string.Empty;
    }
}
