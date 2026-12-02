namespace FoodEmolite.Application.DTOs.Email;

public class EmailSettingsDto
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public bool EnableSsl { get; set; } = true;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string AppPassword { get; set; } = string.Empty;
}

/// <summary>Người nhận thông báo phía admin (tài khoản admin nằm bên MusicEmolite nên cấu hình email ở đây).</summary>
public class AdminNotificationSettingsDto
{
    public List<string> Emails { get; set; } = new();

    /// <summary>URL trang quản trị AdminEmolite, vd https://admin.emolite.vn — dùng cho nút trong mail.</summary>
    public string AdminPortalUrl { get; set; } = string.Empty;
}
