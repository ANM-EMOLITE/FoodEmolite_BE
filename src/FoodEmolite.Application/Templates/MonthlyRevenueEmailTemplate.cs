using FoodEmolite.Application.DTOs.Revenue;
using System.Globalization;
using System.Net;

namespace FoodEmolite.Application.Templates;

public static class MonthlyRevenueEmailTemplate
{
    private const string Font = "'Google Sans','Segoe UI',Roboto,Arial,sans-serif";

    public static string Build(string storeName, string monthLabel, AgentRevenueResponseDto data, AgentRevenueResponseDto? previous,
        IReadOnlyList<TopSellingProductDto> topProducts, string? webUrl)
    {
        var vi = CultureInfo.GetCultureInfo("vi-VN");
        var store = WebUtility.HtmlEncode(storeName);
        string Number(decimal value) => value.ToString("#,##0", vi);
        webUrl = webUrl?.TrimEnd('/');
        string Logo(int size) => string.IsNullOrWhiteSpace(webUrl) ? "" :
            $"<td valign=\"middle\" style=\"padding-right:12px;\"><img src=\"{webUrl}/email-icons/logo.png\" width=\"{size}\" height=\"{size}\" alt=\"FoodEmolite\" style=\"display:block;border:0;border-radius:12px;\"></td>";

        var paid = data.LineChart.Sum(x => x.OrderCount);
        var previousPaid = previous?.LineChart.Sum(x => x.OrderCount) ?? 0;

        string Change(decimal current, decimal? before, bool lowerIsBetter = false)
        {
            if (before is null || before == 0)
                return "<p style=\"margin:4px 0 0;font-size:13px;color:#9AA0A6;\">&nbsp;</p>";

            var percent = (current - before.Value) / before.Value;
            var good = lowerIsBetter ? percent <= 0 : percent >= 0;
            var sign = percent > 0 ? "+" : "";
            return $"<p style=\"margin:4px 0 0;font-size:13px;font-weight:700;color:{(good ? "#188038" : "#D93025")};\">{sign}{percent.ToString("0%", vi)}</p>";
        }

        string Metric(string icon, string value, string label, string change) => $"""
            <td width="33%" valign="top" style="padding:0 8px 24px 0;">
              <table role="presentation" cellpadding="0" cellspacing="0"><tr>
                <td valign="top" width="32" style="padding:4px 8px 0 0;">{(string.IsNullOrWhiteSpace(webUrl) ? "" : $"<img src=\"{webUrl}/email-icons/{icon}.png\" width=\"24\" height=\"24\" alt=\"\" style=\"display:block;border:0;\">")}</td>
                <td valign="top">
                  <p style="margin:0;font-size:26px;line-height:1.1;color:#3C4043;">{value}</p>
                  <p style="margin:6px 0 0;font-size:14px;line-height:1.4;color:#5F6368;">{label}</p>
                  {change}
                </td>
              </tr></table>
            </td>
            """;

        var metrics = $"""
            <tr>
              {Metric("revenue", Number(data.TotalRevenue), "doanh thu (đ)", Change(data.TotalRevenue, previous?.TotalRevenue))}
              {Metric("profit", Number(data.TotalProfit), "lợi nhuận (đ)", Change(data.TotalProfit, previous?.TotalProfit))}
              {Metric("orders", Number(data.TotalOrders), "tổng số đơn", Change(data.TotalOrders, previous?.TotalOrders))}
            </tr>
            <tr>
              {Metric("paid", Number(paid), "đơn đã thanh toán", Change(paid, previousPaid))}
              {Metric("average", Number(paid > 0 ? Math.Round(data.TotalRevenue / paid) : 0), "TB mỗi đơn (đ)",
                  Change(paid > 0 ? data.TotalRevenue / paid : 0, previousPaid > 0 ? previous!.TotalRevenue / previousPaid : null))}
              {Metric("cancelled", Number(data.TotalCancelledOrders), "đơn huỷ / hoàn", Change(data.TotalCancelledOrders, previous?.TotalCancelledOrders, true))}
            </tr>
            """;

        var products = string.Concat(topProducts.Take(3).Select((x, i) => $"""
            <td width="33%" valign="top" style="padding:0 8px 0 0;">
              <table role="presentation" cellpadding="0" cellspacing="0"><tr>
                <td valign="top" style="padding-right:12px;font-size:15px;color:#5F6368;">{i + 1}</td>
                <td valign="top">
                  <p style="margin:0;font-size:15px;color:#3C4043;">{WebUtility.HtmlEncode(x.FoodName)}</p>
                  <p style="margin:6px 0 0;font-size:13px;font-weight:700;color:#5F6368;">{Number(x.QuantitySold)} phần</p>
                </td>
              </tr></table>
            </td>
            """));

        var button = string.IsNullOrWhiteSpace(webUrl) ? "" : $"""
            <tr><td style="padding:0 40px 32px;">
              <a href="{WebUtility.HtmlEncode(webUrl + "/agent/revenue")}" style="display:inline-block;background:#6D28D9;color:#FFFFFF;font-size:15px;font-weight:600;text-decoration:none;padding:13px 24px;border-radius:999px;">Xem báo cáo đầy đủ</a>
            </td></tr>
            """;

        var productSection = topProducts.Count == 0 ? "" : $"""
            <tr><td style="padding:8px 40px 32px;">
              <p style="margin:0 0 16px;font-size:16px;font-weight:700;color:#202124;">Món bán chạy hàng đầu</p>
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr>{products}</tr></table>
            </td></tr>
            """;

        return $"""
            <!DOCTYPE html>
            <html lang="vi">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Hiệu suất cửa hàng tháng {monthLabel}</title></head>
            <body style="margin:0;padding:0;background:#FFFFFF;font-family:{Font};">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#FFFFFF;">
                <tr><td align="center" style="padding:24px 12px;">
                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:640px;">
                    <tr><td style="padding:8px 40px 28px;">
                      <table role="presentation" cellpadding="0" cellspacing="0"><tr>
                        {Logo(48)}
                        <td valign="middle">
                          <p style="margin:0;font-size:18px;line-height:1.1;font-weight:700;color:#202124;">Food</p>
                          <p style="margin:2px 0 0;font-size:11px;font-weight:700;letter-spacing:.25em;color:#8B5CF6;">EMOLITE</p>
                        </td>
                      </tr></table>
                    </td></tr>
                    <tr><td style="padding:0 40px 12px;">
                      <h1 style="margin:0;font-size:32px;line-height:1.25;font-weight:600;color:#202124;">Hiệu suất cửa hàng của bạn tháng {monthLabel}: {Number(data.TotalOrders)} đơn hàng</h1>
                    </td></tr>
                    <tr><td style="padding:0 40px 28px;">
                      <p style="margin:0;font-size:16px;line-height:1.6;color:#5F6368;">Xem kết quả kinh doanh của <strong style="color:#3C4043;">{store}</strong> trong tháng {monthLabel} so với tháng trước đó.</p>
                    </td></tr>
                    {button}
                    <tr><td style="padding:0 40px 8px;">
                      <p style="margin:0 0 20px;font-size:16px;font-weight:700;color:#202124;">Tóm tắt hiệu suất của bạn</p>
                      <table role="presentation" width="100%" cellpadding="0" cellspacing="0">{metrics}</table>
                      <p style="margin:0 0 28px;font-size:13px;line-height:1.6;font-style:italic;color:#5F6368;">*Doanh thu và lợi nhuận chỉ tính các đơn đã thanh toán. Chi tiết theo ngày, theo giờ và từng món nằm trong file Excel đính kèm.</p>
                    </td></tr>
                    {productSection}
                    <tr><td style="padding:16px 40px 36px;border-top:1px solid #E8EAED;">
                      <table role="presentation" cellpadding="0" cellspacing="0" style="margin-top:20px;"><tr>
                        <td style="width:48px;height:48px;border-radius:50%;background:#EDE9FE;text-align:center;font-size:22px;font-weight:700;color:#6D28D9;font-family:Georgia,serif;">i</td>
                      </tr></table>
                      <p style="margin:20px 0 8px;font-size:26px;font-weight:600;color:#202124;">Bạn cần trợ giúp?</p>
                      <p style="margin:0;font-size:15px;line-height:1.6;color:#5F6368;">Vào mục <strong style="color:#3C4043;">Thống kê</strong> trong trang quản lý cửa hàng để xem số liệu theo khoảng thời gian bất kỳ, hoặc liên hệ đội ngũ FoodEmolite nếu số liệu chưa đúng.</p>
                    </td></tr>
                    <tr><td style="background:#F8F9FA;padding:28px 40px;">
                      <table role="presentation" cellpadding="0" cellspacing="0"><tr>
                        <td valign="middle" style="padding-right:20px;border-right:1px solid #BDC1C6;">
                          <table role="presentation" cellpadding="0" cellspacing="0"><tr>
                            {Logo(40)}
                            <td valign="middle">
                              <span style="font-size:18px;font-weight:700;color:#80868B;">Food</span><br>
                              <span style="font-size:11px;font-weight:700;letter-spacing:.25em;color:#9AA0A6;">EMOLITE</span>
                            </td>
                          </tr></table>
                        </td>
                        <td valign="middle" style="padding-left:20px;font-size:12px;line-height:1.6;color:#5F6368;">© {DateTime.Now.Year} FoodEmolite<br>Báo cáo tự động gửi vào ngày 1 hằng tháng</td>
                      </tr></table>
                      <p style="margin:20px 0 0;font-size:12px;line-height:1.6;color:#5F6368;">Bạn nhận được mail này vì là chủ cửa hàng <strong>{store}</strong> trên FoodEmolite. Đây là mail tự động, vui lòng không trả lời.</p>
                    </td></tr>
                  </table>
                </td></tr>
              </table>
            </body>
            </html>
            """;
    }
}
