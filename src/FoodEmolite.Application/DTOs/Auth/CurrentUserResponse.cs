namespace FoodEmolite.Application.DTOs.Auth;

public class CurrentUserResponse
{
    public long Id { get; set; }

    public string RefCode { get; set; }

    public string Username { get; set; }

    public string Email { get; set; }

    public string Role { get; set; }

    public bool IsStoreOwner { get; set; }

    /// <summary>Tên vai trò của nhân viên trong cửa hàng (null nếu không phải nhân viên).</summary>
    public string? StoreRoleName { get; set; }

    /// <summary>Mã quyền trong cửa hàng, chủ cửa hàng có đủ mọi quyền.</summary>
    public IReadOnlyCollection<string> Permissions { get; set; } = [];
}