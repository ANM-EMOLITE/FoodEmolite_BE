using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

[Table("store_roles", Schema = "food_emolite")]
public class StoreRole : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    /// <summary>Có giá trị = vai trò cố định của hệ thống (không xoá, không đổi tên được).</summary>
    [Column("fixed_code")]
    public string? FixedCode { get; set; }

    [Column("role_name")]
    public string RoleName { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    [Column("permissions")]
    public List<string> Permissions { get; set; } = [];

    [Column("is_deleted")]
    public bool IsDeleted { get; set; } = false;
}
