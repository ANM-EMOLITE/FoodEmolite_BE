using System.Net;

namespace FoodEmolite.Application.Templates;

public static class EmailLayout
{
    public const string Font = "'Google Sans','Segoe UI',Roboto,Arial,sans-serif";

    public static string Icon(string? webUrl, string name, int size) => string.IsNullOrWhiteSpace(webUrl) ? "" :
        $"<img src=\"{webUrl.TrimEnd('/')}/email-icons/{name}.png\" width=\"{size}\" height=\"{size}\" alt=\"\" style=\"display:block;border:0;\">";

    public static string Build(string? webUrl, string title, string preheader, string content, string footerReason)
    {
        string Logo(int size) => string.IsNullOrWhiteSpace(webUrl) ? "" :
            $"<td valign=\"middle\" style=\"padding-right:12px;\"><img src=\"{webUrl.TrimEnd('/')}/email-icons/logo.png\" width=\"{size}\" height=\"{size}\" alt=\"FoodEmolite\" style=\"display:block;border:0;border-radius:12px;\"></td>";

        return $"""
            <!DOCTYPE html>
            <html lang="vi">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{WebUtility.HtmlEncode(title)}</title></head>
            <body style="margin:0;padding:0;background:#FFFFFF;font-family:{Font};">
              <div style="display:none;max-height:0;overflow:hidden;opacity:0;">{WebUtility.HtmlEncode(preheader)}</div>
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
                    {content}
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
                        <td valign="middle" style="padding-left:20px;font-size:12px;line-height:1.6;color:#5F6368;">© {DateTime.Now.Year} FoodEmolite<br>Đặt món nhanh, tích điểm đổi quà</td>
                      </tr></table>
                      <p style="margin:20px 0 0;font-size:12px;line-height:1.6;color:#5F6368;">{footerReason} Đây là mail tự động, vui lòng không trả lời.</p>
                    </td></tr>
                  </table>
                </td></tr>
              </table>
            </body>
            </html>
            """;
    }
}
