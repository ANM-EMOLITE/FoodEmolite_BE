using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

[Table("store_staffs", Schema = "food_emolite")]
public class StoreStaff : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("account_id")]
    public long AccountId { get; set; }

    [Column("role_id")]
    public long RoleId { get; set; }

    [Column("staff_code")]
    public string StaffCode { get; set; } = string.Empty;

    [Column("is_deleted")]
    public bool IsDeleted { get; set; } = false;
}
