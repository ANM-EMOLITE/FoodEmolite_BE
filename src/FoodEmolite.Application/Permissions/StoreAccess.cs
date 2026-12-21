using FoodEmolite.Domain.Entities;

namespace FoodEmolite.Application.Permissions;

/// <summary>Quyền của một tài khoản trong cửa hàng: chủ cửa hàng (toàn quyền) hoặc nhân viên (theo vai trò).</summary>
public class StoreAccess
{
    public Store Store { get; init; } = null!;
    public bool IsOwner { get; init; }
    public long? RoleId { get; init; }
    public string? RoleName { get; init; }
    public IReadOnlyCollection<string> Permissions { get; init; } = [];

    /// <summary>Có ít nhất một trong các quyền.</summary>
    public bool HasAny(params string[] codes) => IsOwner || codes.Any(Permissions.Contains);

    public bool HasAll(IEnumerable<string> codes) => IsOwner || codes.All(Permissions.Contains);
}
