using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum OrderDebtType : short
{
    /// <summary>"Tôi phải trả": huỷ đơn đã thanh toán mà không hoàn vào ví khách.</summary>
    StoreOwes = 1,
    /// <summary>"Khách phải trả": đơn quá 24h vẫn chưa thanh toán.</summary>
    CustomerOwes = 2
}

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum OrderDebtStatus : short
{
    Open = 1,
    Resolved = 2,
    /// <summary>Đơn bị huỷ khi khách còn nợ → không còn nợ.</summary>
    Voided = 3
}

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum OrderDebtResolveMethod : short
{
    /// <summary>Đại lý hoàn tiền vào ví khách.</summary>
    Wallet = 1,
    /// <summary>Đã trả / đã thu bên ngoài (tiền mặt, chuyển khoản riêng).</summary>
    Manual = 2,
    /// <summary>Đơn được xác nhận thanh toán.</summary>
    OrderPaid = 3
}
