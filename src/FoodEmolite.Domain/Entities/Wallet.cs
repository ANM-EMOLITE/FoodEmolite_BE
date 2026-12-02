using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Ví chung toàn hệ thống của khách: tài khoản đăng nhập (customer_account_id) hoặc khách vãng lai (customer_id).</summary>
[Table("wallets", Schema = "food_emolite")]
public class Wallet : BaseEntity
{
    [Column("customer_account_id")]
    public long? CustomerAccountId { get; set; }

    [Column("customer_id")]
    public long? CustomerId { get; set; }

    [Column("balance", TypeName = "numeric(18,2)")]
    public decimal Balance { get; set; }
}
