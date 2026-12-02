using System.Net;

namespace FoodEmolite.Application.Templates;

/// <summary>Mail gửi admin khi đại lý có cửa hàng bị ẩn xin mở lại. Viết bằng bảng + CSS inline để hiển thị đúng trên Gmail/Outlook.</summary>
public static class StoreReopenEmailTemplate
{
    public static string Build(
        string storeName,
        string storeRefCode,
        string? storePhone,
        string? storeAddress,
        string ownerName,
        string? ownerEmail,
        string? message,
        DateTime requestedAt,
        string adminUrl)
    {
        static string E(string? value) => WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(value) ? "—" : value.Trim());

        string Row(string label, string? value) => $"""
            <tr>
              <td style="padding:10px 0;border-bottom:1px solid #EDE9FE;color:#6B6880;font-size:14px;width:140px;vertical-align:top;">{label}</td>
              <td style="padding:10px 0;border-bottom:1px solid #EDE9FE;color:#1E1B3A;font-size:14px;font-weight:600;">{E(value)}</td>
            </tr>
            """;

        var messageBlock = string.IsNullOrWhiteSpace(message)
            ? ""
            : $"""
              <tr>
                <td style="padding:0 32px 24px;">
                  <p style="margin:0 0 8px;color:#6B6880;font-size:13px;font-weight:600;text-transform:uppercase;letter-spacing:.06em;">Lời nhắn của đại lý</p>
                  <div style="border-left:4px solid #8B5CF6;background:#F5F3FF;border-radius:0 10px 10px 0;padding:14px 16px;color:#1E1B3A;font-size:15px;line-height:1.6;white-space:pre-line;">{E(message)}</div>
                </td>
              </tr>
              """;

        return $"""
            <!DOCTYPE html>
            <html lang="vi">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Yêu cầu mở lại cửa hàng</title></head>
            <body style="margin:0;padding:0;background:#F3F1FA;font-family:'Segoe UI',Roboto,Arial,sans-serif;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#F3F1FA;padding:32px 12px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#FFFFFF;border-radius:18px;overflow:hidden;border:1px solid #E4DFF5;">
                      <tr>
                        <td style="background:#6D28D9;padding:24px 32px;">
                          <p style="margin:0;color:#FFFFFF;font-size:20px;font-weight:800;letter-spacing:.02em;">Food <span style="color:#DDD6FE;font-weight:600;letter-spacing:.2em;font-size:13px;">EMOLITE</span></p>
                          <p style="margin:6px 0 0;color:#DDD6FE;font-size:13px;">Thông báo dành cho quản trị viên</p>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding:28px 32px 8px;">
                          <span style="display:inline-block;background:#FEF3C7;color:#92400E;font-size:12px;font-weight:700;padding:5px 12px;border-radius:999px;">CỬA HÀNG ĐANG BỊ ẨN</span>
                          <h1 style="margin:14px 0 6px;color:#1E1B3A;font-size:22px;line-height:1.35;">Yêu cầu mở lại cửa hàng</h1>
                          <p style="margin:0;color:#6B6880;font-size:15px;line-height:1.6;">
                            Đại lý <strong style="color:#1E1B3A;">{E(ownerName)}</strong> vừa gửi yêu cầu hiển thị lại cửa hàng
                            <strong style="color:#6D28D9;">“{E(storeName)}”</strong>.
                          </p>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding:16px 32px 24px;">
                          <table role="presentation" width="100%" cellpadding="0" cellspacing="0">
                            {Row("Cửa hàng", storeName)}
                            {Row("Mã cửa hàng", storeRefCode)}
                            {Row("Số điện thoại", storePhone)}
                            {Row("Địa chỉ", storeAddress)}
                            {Row("Chủ cửa hàng", ownerName)}
                            {Row("Email đại lý", ownerEmail)}
                            {Row("Thời gian gửi", requestedAt.ToString("HH:mm dd/MM/yyyy"))}
                          </table>
                        </td>
                      </tr>

                      {messageBlock}

                      <tr>
                        <td align="center" style="padding:4px 32px 32px;">
                          <a href="{WebUtility.HtmlEncode(adminUrl)}" target="_blank"
                             style="display:inline-block;background:#7C3AED;color:#FFFFFF;text-decoration:none;font-size:15px;font-weight:700;padding:14px 32px;border-radius:999px;">
                            Mở trang quản trị cửa hàng →
                          </a>
                          <p style="margin:14px 0 0;color:#9A97AD;font-size:12px;line-height:1.5;">
                            Vào trang quản trị để xem lại và bấm “Hiển thị” nếu đồng ý mở lại cửa hàng.
                          </p>
                        </td>
                      </tr>

                      <tr>
                        <td style="background:#FAF8FF;border-top:1px solid #EDE9FE;padding:16px 32px;color:#9A97AD;font-size:12px;text-align:center;">
                          Mail được gửi tự động từ hệ thống FoodEmolite. Vui lòng không trả lời mail này.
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
