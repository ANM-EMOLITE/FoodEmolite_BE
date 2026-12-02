using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Cấu hình hệ thống dạng key-value, admin sửa trên AdminEmolite (tài khoản nhận nạp ví, mặc định hoàn vào ví...).</summary>
[Table("system_settings", Schema = "food_emolite")]
public class SystemSetting : BaseEntity
{
    [Column("key")]
    public string Key { get; set; } = string.Empty;

    [Column("value")]
    public string? Value { get; set; }
}
