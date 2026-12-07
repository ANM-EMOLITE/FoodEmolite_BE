using FoodEmolite.Application.DTOs.Revenue;
using System.Globalization;
using System.Net;

namespace FoodEmolite.Application.Templates;

public static class MonthlyRevenueEmailTemplate
{
    public static string Build(string storeName, string monthLabel, AgentRevenueResponseDto data)
    {
        var vi = CultureInfo.GetCultureInfo("vi-VN");
        string Money(decimal value) => value.ToString("#,##0", vi) + "đ";

        string Row(string label, string value) => $"""
            <tr>
              <td style="padding:10px 0;border-bottom:1px solid #EDE9FE;color:#6B6880;font-size:14px;">{label}</td>
              <td style="padding:10px 0;border-bottom:1px solid #EDE9FE;color:#1E1B3A;font-size:14px;font-weight:600;text-align:right;">{value}</td>
            </tr>
            """;

        return $"""
            <!DOCTYPE html>
            <html lang="vi">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Báo cáo doanh thu tháng {monthLabel}</title></head>
            <body style="margin:0;padding:0;background:#F3F1FA;font-family:'Segoe UI',Roboto,Arial,sans-serif;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#F3F1FA;padding:32px 12px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#FFFFFF;border-radius:18px;overflow:hidden;border:1px solid #E4DFF5;">
                      <tr>
                        <td style="background:#6D28D9;padding:24px 32px;">
                          <p style="margin:0;color:#FFFFFF;font-size:20px;font-weight:800;letter-spacing:.02em;">Food <span style="color:#DDD6FE;font-weight:600;letter-spacing:.2em;font-size:13px;">EMOLITE</span></p>
                          <p style="margin:6px 0 0;color:#DDD6FE;font-size:13px;">Báo cáo dành cho đại lý</p>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:28px 32px 8px;">
                          <h1 style="margin:0 0 6px;color:#1E1B3A;font-size:22px;line-height:1.35;">Báo cáo doanh thu tháng {monthLabel}</h1>
                          <p style="margin:0;color:#6B6880;font-size:15px;line-height:1.6;">
                            Tổng kết hoạt động của cửa hàng <strong style="color:#6D28D9;">“{WebUtility.HtmlEncode(storeName)}”</strong> trong tháng {monthLabel}.
                          </p>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:16px 32px 24px;">
                          <table role="presentation" width="100%" cellpadding="0" cellspacing="0">
                            {Row("Tổng số đơn", data.TotalOrders.ToString("#,##0", vi))}
                            {Row("Đơn huỷ / hoàn", data.TotalCancelledOrders.ToString("#,##0", vi))}
                            {Row("Doanh thu (đơn đã thanh toán)", Money(data.TotalRevenue))}
                            {Row("Giá vốn", Money(data.TotalCost))}
                            {Row("Lợi nhuận", Money(data.TotalProfit))}
                          </table>
                          <p style="margin:18px 0 0;color:#6B6880;font-size:14px;line-height:1.6;">
                            Chi tiết theo ngày, giờ cao điểm và món bán chạy nằm trong file Excel đính kèm.
                          </p>
                        </td>
                      </tr>
                      <tr>
                        <td style="background:#FAF8FF;border-top:1px solid #EDE9FE;padding:16px 32px;color:#9A97AD;font-size:12px;text-align:center;">
                          Mail được gửi tự động từ hệ thống FoodEmolite vào đầu mỗi tháng. Vui lòng không trả lời mail này.
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }
}
