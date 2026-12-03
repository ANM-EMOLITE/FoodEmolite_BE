using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities
{
    [Table("customers", Schema = "food_emolite")]
    public class Customer : BaseEntity
    {
        [Column("customer_code")]
        public string CustomerCode { get; set; }

        [Column("customer_name")]
        public string CustomerName { get; set; }

        [Column("device_id")]
        public string DeviceId { get; set; }

        /// <summary>Tài khoản thật đã nhận dữ liệu của khách vãng lai này; khác null thì không dùng làm khách vãng lai nữa.</summary>
        [Column("linked_account_id")]
        public long? LinkedAccountId { get; set; }

        [Column("linked_at")]
        public DateTime? LinkedAt { get; set; }

        [Column("device_secret_hash")]
        public string? DeviceSecretHash { get; set; }
    }
}
