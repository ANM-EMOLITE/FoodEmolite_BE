namespace FoodEmolite.Application.DTOs.Staff;

public class StoreRoleResponseDto
{
    public long Id { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsFixed { get; set; }
    public int StaffCount { get; set; }
    public List<string> Permissions { get; set; } = [];
    /// <summary>Người đang đăng nhập được sửa/xoá/gán vai trò này (không vượt quá quyền của chính họ).</summary>
    public bool CanManage { get; set; }
}

public class SaveStoreRoleRequestDto
{
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<string> Permissions { get; set; } = [];
}
