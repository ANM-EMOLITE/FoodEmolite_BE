namespace FoodEmolite.Application.DTOs.Staff;

public class StoreStaffSearchRequest
{
    public string? Keyword { get; set; }
    public long? RoleId { get; set; }
}

public class StoreStaffResponseDto
{
    public long Id { get; set; }
    public string StaffCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public long RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    /// <summary>Chính là người đang đăng nhập.</summary>
    public bool IsSelf { get; set; }
    /// <summary>Người đang đăng nhập được sửa/xoá nhân viên này (vai trò không vượt quá quyền của họ).</summary>
    public bool CanManage { get; set; }
}

public class SaveStoreStaffRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Email { get; set; } = string.Empty;
    /// <summary>Chỉ dùng khi thêm mới, sửa thì bỏ qua.</summary>
    public string? Username { get; set; }
    /// <summary>Bắt buộc khi thêm mới; khi sửa để trống là giữ mật khẩu cũ.</summary>
    public string? Password { get; set; }
    public long RoleId { get; set; }
}
