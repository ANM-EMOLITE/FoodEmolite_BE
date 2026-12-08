using FoodEmolite.Application.DTOs.Email;
using System.Globalization;
using System.Net;

namespace FoodEmolite.Application.Templates;

public static class CustomerOrderEmailTemplate
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public static string Created(OrderEmailData order, string? webUrl)
    {
        var payHint = order.PaymentMethod == "BANK_TRANSFER"
            ? Notice("#F3E8FF", "#6D28D9", "Đơn sẽ được xác nhận ngay khi cửa hàng nhận được chuyển khoản của bạn.")
            : order.PaymentMethod == "CASH"
                ? Notice("#F3E8FF", "#6D28D9", "Bạn thanh toán tiền mặt khi nhận món.")
                : "";

        var content = Hero(webUrl, "order-created", "#F3E8FF", "Đã nhận đơn", "#6D28D9",
                $"Cảm ơn bạn đã đặt món, {Encode(order.CustomerName)}!",
                $"<strong style=\"color:#3C4043;\">{Encode(order.StoreName)}</strong> đã nhận đơn <strong style=\"color:#3C4043;\">#{Encode(order.OrderCode)}</strong> và đang chuẩn bị cho bạn.")
            + Button(webUrl, "/user/history", "Theo dõi đơn hàng")
            + Section(payHint + OrderDetails(order) + ItemsTable(order) + StoreInfo(order, webUrl));

        return EmailLayout.Build(webUrl, $"Đã nhận đơn #{order.OrderCode}", $"{order.StoreName} đã nhận đơn #{order.OrderCode} - {Money(order.TotalAmount)}", content, Reason(order));
    }

    public static string Paid(OrderEmailData order, string? webUrl)
    {
        var points = order.PointsEarned > 0
            ? Notice("#FEF3C7", "#B45309", $"&#9733; Bạn được cộng <strong>+{order.PointsEarned} điểm</strong> tích luỹ tại {Encode(order.StoreName)}. Dùng điểm để đổi quà ở lần đặt sau nhé!")
            : "";

        var content = Hero(webUrl, "order-paid", "#E6F4EA", "Đã thanh toán", "#188038",
                $"Thanh toán thành công {Money(order.TotalAmount)}",
                $"Đơn <strong style=\"color:#3C4043;\">#{Encode(order.OrderCode)}</strong> tại <strong style=\"color:#3C4043;\">{Encode(order.StoreName)}</strong> đã được thanh toán. Chúc bạn ngon miệng!")
            + Button(webUrl, "/user/history", "Đánh giá đơn hàng")
            + Section(points + OrderDetails(order) + ItemsTable(order) + StoreInfo(order, webUrl));

        return EmailLayout.Build(webUrl, $"Đơn #{order.OrderCode} đã thanh toán", $"Đã thanh toán {Money(order.TotalAmount)} cho đơn #{order.OrderCode}", content, Reason(order));
    }

    public static string Cancelled(OrderEmailData order, string? webUrl)
    {
        var reason = string.IsNullOrWhiteSpace(order.CancelReason) ? "" : $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 24px;"><tr>
              <td style="border-left:4px solid #D93025;background:#FCE8E6;border-radius:0 12px 12px 0;padding:14px 18px;">
                <p style="margin:0;font-size:13px;font-weight:700;color:#A50E0E;">Lý do huỷ</p>
                <p style="margin:4px 0 0;font-size:15px;line-height:1.6;color:#3C4043;">{Encode(order.CancelReason)}</p>
              </td>
            </tr></table>
            """;

        var content = Hero(webUrl, "order-cancelled", "#FCE8E6", "Đã huỷ", "#D93025",
                $"Đơn hàng #{Encode(order.OrderCode)} đã bị huỷ",
                $"Rất tiếc, đơn của bạn tại <strong style=\"color:#3C4043;\">{Encode(order.StoreName)}</strong> đã bị huỷ. Nếu bạn đã chuyển khoản, vui lòng liên hệ cửa hàng để được hỗ trợ hoàn tiền.")
            + Button(webUrl, "/user/welcome", "Đặt lại món")
            + Section(reason + OrderDetails(order) + ItemsTable(order) + StoreInfo(order, webUrl));

        return EmailLayout.Build(webUrl, $"Đơn #{order.OrderCode} đã huỷ", $"Đơn #{order.OrderCode} tại {order.StoreName} đã bị huỷ", content, Reason(order));
    }

    public static string CancelledByCustomer(OrderEmailData order, string? webUrl)
    {
        var content = Hero(webUrl, "order-cancelled", "#F1F3F4", "Bạn đã huỷ đơn", "#5F6368",
                $"Bạn đã huỷ đơn #{Encode(order.OrderCode)}",
                $"Đơn của bạn tại <strong style=\"color:#3C4043;\">{Encode(order.StoreName)}</strong> đã được huỷ theo yêu cầu. Nếu đây không phải thao tác của bạn, hãy đổi mật khẩu tài khoản và liên hệ cửa hàng ngay.")
            + Button(webUrl, "/user/welcome", "Đặt món khác")
            + Section(Notice("#F3E8FF", "#6D28D9", "Không sao cả, món ngon vẫn luôn chờ bạn. Bạn có thể đặt lại bất cứ lúc nào chỉ với vài thao tác.")
                + OrderDetails(order) + ItemsTable(order) + StoreInfo(order, webUrl));

        return EmailLayout.Build(webUrl, $"Bạn đã huỷ đơn #{order.OrderCode}", $"Đơn #{order.OrderCode} tại {order.StoreName} đã được huỷ theo yêu cầu của bạn", content, Reason(order));
    }

    public static string Reviewed(OrderEmailData order, OrderReviewEmailData review, string? webUrl)
    {
        var happy = review.Rating >= 4;
        var stars = string.Concat(Enumerable.Range(1, 5).Select(i => $"<span style=\"color:{(i <= review.Rating ? "#F59E0B" : "#DADCE0")};\">&#9733;</span>"));
        var reasons = review.Reasons.Count == 0 ? "" :
            $"<p style=\"margin:12px 0 0;\">{string.Concat(review.Reasons.Select(x => $"<span style=\"display:inline-block;margin:0 6px 6px 0;padding:4px 12px;border-radius:999px;background:#F1F3F4;font-size:13px;color:#3C4043;\">{Encode(x)}</span>"))}</p>";
        var comment = string.IsNullOrWhiteSpace(review.Comment) ? "" :
            $"<p style=\"margin:12px 0 0;font-size:15px;line-height:1.6;font-style:italic;color:#3C4043;\">“{Encode(review.Comment)}”</p>";

        var quote = $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 24px;"><tr>
              <td style="border:1px solid #E8EAED;border-radius:16px;padding:18px 20px;">
                <p style="margin:0;font-size:13px;color:#5F6368;">Đánh giá của bạn cho đơn #{Encode(order.OrderCode)}</p>
                <p style="margin:6px 0 0;font-size:26px;letter-spacing:2px;line-height:1;">{stars}</p>
                {reasons}{comment}
              </td>
            </tr></table>
            """;

        var points = review.PointsEarned > 0
            ? Notice("#FEF3C7", "#B45309", $"&#9733; Cảm ơn bạn đã dành thời gian đánh giá, bạn được cộng <strong>+{review.PointsEarned} điểm</strong> tích luỹ.")
            : "";

        var promise = happy ? "" : Notice("#FEF7E0", "#B06000",
            $"<strong>{Encode(order.StoreName)}</strong> đã nhận được phản hồi của bạn và sẽ cải thiện ngay. Nếu cần hỗ trợ thêm, bạn có thể liên hệ trực tiếp cửa hàng theo thông tin bên dưới.");

        var content = (happy
                ? Hero(webUrl, "review-thanks", "#FCE8EC", "Cảm ơn bạn", "#E11D48",
                    $"Cảm ơn bạn đã đánh giá {review.Rating} sao!",
                    $"Phản hồi của bạn là động lực để <strong style=\"color:#3C4043;\">{Encode(order.StoreName)}</strong> tiếp tục phục vụ những món ngon nhất. Hẹn gặp lại bạn ở đơn tiếp theo!")
                : Hero(webUrl, "review-sorry", "#FEF7E0", "Lời xin lỗi", "#B06000",
                    "Xin lỗi vì trải nghiệm chưa trọn vẹn",
                    $"Chúng tôi rất tiếc khi đơn <strong style=\"color:#3C4043;\">#{Encode(order.OrderCode)}</strong> tại <strong style=\"color:#3C4043;\">{Encode(order.StoreName)}</strong> chưa làm bạn hài lòng. Cảm ơn bạn đã thẳng thắn chia sẻ."))
            + Button(webUrl, "/user/welcome", happy ? "Đặt món lần nữa" : "Xem lại cửa hàng")
            + Section(quote + promise + points + StoreInfo(order, webUrl));

        return EmailLayout.Build(webUrl, happy ? "Cảm ơn bạn đã đánh giá" : "Xin lỗi vì trải nghiệm chưa tốt",
            happy ? $"Cảm ơn bạn đã đánh giá {review.Rating} sao cho {order.StoreName}" : $"{order.StoreName} xin lỗi vì trải nghiệm chưa tốt", content, Reason(order));
    }

    private static string Hero(string? webUrl, string icon, string iconBg, string badge, string color, string title, string description) => $"""
        <tr><td style="padding:0 40px 8px;">
          <table role="presentation" cellpadding="0" cellspacing="0"><tr>
            <td width="72" height="72" align="center" valign="middle" style="width:72px;height:72px;border-radius:50%;background:{iconBg};">{EmailLayout.Icon(webUrl, icon, 40)}</td>
          </tr></table>
          <p style="margin:20px 0 0;"><span style="display:inline-block;padding:4px 12px;border-radius:999px;background:{iconBg};font-size:12px;font-weight:700;letter-spacing:.04em;color:{color};text-transform:uppercase;">{badge}</span></p>
          <h1 style="margin:12px 0 0;font-size:30px;line-height:1.3;font-weight:600;color:#202124;">{title}</h1>
          <p style="margin:12px 0 28px;font-size:16px;line-height:1.6;color:#5F6368;">{description}</p>
        </td></tr>
        """;

    private static string Button(string? webUrl, string path, string text) => string.IsNullOrWhiteSpace(webUrl) ? "" : $"""
        <tr><td style="padding:0 40px 32px;">
          <a href="{Encode(webUrl.TrimEnd('/') + path)}" style="display:inline-block;background:#6D28D9;color:#FFFFFF;font-size:15px;font-weight:600;text-decoration:none;padding:13px 24px;border-radius:999px;">{text}</a>
        </td></tr>
        """;

    private static string Section(string body) => $"<tr><td style=\"padding:0 40px 32px;\">{body}</td></tr>";

    private static string Notice(string background, string color, string html) => $"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 24px;"><tr>
          <td style="background:{background};border-radius:12px;padding:14px 18px;font-size:14px;line-height:1.6;color:{color};">{html}</td>
        </tr></table>
        """;

    private static string OrderDetails(OrderEmailData order)
    {
        string Cell(string label, string value) => $"""
            <td width="50%" valign="top" style="padding:0 8px 16px 0;">
              <p style="margin:0;font-size:13px;color:#5F6368;">{label}</p>
              <p style="margin:4px 0 0;font-size:15px;color:#202124;">{value}</p>
            </td>
            """;

        var payment = order.PaymentMethod switch { "CASH" => "Tiền mặt", "WALLET" => "Ví FoodEmolite", _ => "Chuyển khoản" };
        var address = order.IsDelivery && !string.IsNullOrWhiteSpace(order.DeliveryAddress)
            ? $"<tr>{Cell("Giao tới", Encode(order.DeliveryAddress))}</tr>" : "";
        var note = string.IsNullOrWhiteSpace(order.Note) ? "" : $"<tr>{Cell("Ghi chú", Encode(order.Note))}</tr>";

        return $"""
            <p style="margin:0 0 16px;font-size:16px;font-weight:700;color:#202124;">Thông tin đơn hàng</p>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0">
              <tr>{Cell("Mã đơn", "#" + Encode(order.OrderCode))}{Cell("Thời gian đặt", order.CreatedAt.ToString("HH:mm, dd/MM/yyyy"))}</tr>
              <tr>{Cell("Hình thức", order.IsDelivery ? "Giao hàng" : "Tại quán")}{Cell("Thanh toán", payment)}</tr>
              {address}{note}
            </table>
            """;
    }

    private static string ItemsTable(OrderEmailData order)
    {
        var rows = string.Concat(order.Items.Select(x => $"""
            <tr>
              <td style="padding:12px 0;border-bottom:1px solid #E8EAED;font-size:15px;color:#202124;">{Encode(x.FoodName)}</td>
              <td align="center" style="padding:12px 8px;border-bottom:1px solid #E8EAED;font-size:15px;color:#5F6368;white-space:nowrap;">x{x.Quantity}</td>
              <td align="right" style="padding:12px 0;border-bottom:1px solid #E8EAED;font-size:15px;color:#202124;white-space:nowrap;">{Money(x.TotalPrice)}</td>
            </tr>
            """));

        var discount = order.LoyaltyDiscount > 0 ? $"""
            <tr>
              <td colspan="2" style="padding:12px 0 0;font-size:14px;color:#5F6368;">Voucher tích điểm</td>
              <td align="right" style="padding:12px 0 0;font-size:14px;color:#188038;white-space:nowrap;">-{Money(order.LoyaltyDiscount)}</td>
            </tr>
            """ : "";

        return $"""
            <p style="margin:8px 0 4px;font-size:16px;font-weight:700;color:#202124;">Món đã đặt</p>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 24px;">
              {rows}{discount}
              <tr>
                <td colspan="2" style="padding:14px 0 0;font-size:16px;font-weight:700;color:#202124;">Tổng cộng</td>
                <td align="right" style="padding:14px 0 0;font-size:20px;font-weight:700;color:#6D28D9;white-space:nowrap;">{Money(order.TotalAmount)}</td>
              </tr>
            </table>
            """;
    }

    private static string StoreInfo(OrderEmailData order, string? webUrl)
    {
        string Line(string icon, string? text) => string.IsNullOrWhiteSpace(text) ? "" : $"""
            <tr>
              <td width="24" valign="top" style="padding:6px 10px 0 0;">{EmailLayout.Icon(webUrl, icon, 16)}</td>
              <td style="padding-top:4px;font-size:14px;line-height:1.5;color:#5F6368;">{Encode(text)}</td>
            </tr>
            """;

        return $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr>
              <td style="background:#F8F9FA;border-radius:16px;padding:18px 20px;">
                <p style="margin:0;font-size:15px;font-weight:700;color:#202124;">{Encode(order.StoreName)}</p>
                <table role="presentation" cellpadding="0" cellspacing="0" style="margin-top:6px;">
                  {Line("map-pin", order.StoreAddress)}{Line("phone", order.StorePhone)}
                </table>
              </td>
            </tr></table>
            """;
    }

    private static string Reason(OrderEmailData order) =>
        $"Bạn nhận được mail này vì đã đặt món tại <strong>{Encode(order.StoreName)}</strong> trên FoodEmolite bằng tài khoản của mình.";

    private static string Money(decimal value) => value.ToString("#,##0", Vi) + "đ";

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
