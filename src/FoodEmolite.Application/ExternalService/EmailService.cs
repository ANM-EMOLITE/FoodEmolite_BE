using FoodEmolite.Application.DTOs.Email;
using FoodEmolite.Application.ExternalService.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;

namespace FoodEmolite.Application.ExternalService;

public class EmailService : IEmailService
{
    private const string BrevoEndpoint = "https://api.brevo.com/v3/smtp/email";
    private static readonly HttpClient Http = new();

    private readonly EmailSettingsDto _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettingsDto> options, ILogger<EmailService> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendEmailAsync(IEnumerable<string> toEmails, string subject, string htmlBody)
    {
        var recipients = toEmails.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();
        var useBrevo = !string.IsNullOrWhiteSpace(_settings.BrevoApiKey);

        if (recipients.Count == 0)
            throw new EmailConfigurationException("Chưa cấu hình email người nhận (AdminNotification:Emails)");

        if (string.IsNullOrWhiteSpace(_settings.SenderEmail))
            throw new EmailConfigurationException("Chưa cấu hình email người gửi (EmailSettings:SenderEmail)");

        if (!useBrevo && string.IsNullOrWhiteSpace(_settings.AppPassword))
            throw new EmailConfigurationException("Chưa cấu hình EmailSettings:BrevoApiKey hoặc EmailSettings:AppPassword");

        var timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds > 0 ? _settings.TimeoutSeconds : 15);
        var stopwatch = Stopwatch.StartNew();

        if (useBrevo)
            await SendViaBrevoAsync(recipients, subject, htmlBody, timeout);
        else
            await SendViaSmtpAsync(recipients, subject, htmlBody, timeout);

        _logger.LogInformation("Đã gửi mail \"{Subject}\" tới {Recipients} qua {Provider} trong {Elapsed} ms",
            subject, string.Join(", ", recipients), useBrevo ? "Brevo API" : "SMTP", stopwatch.ElapsedMilliseconds);
    }

    private async Task SendViaBrevoAsync(List<string> recipients, string subject, string htmlBody, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        using var request = new HttpRequestMessage(HttpMethod.Post, BrevoEndpoint)
        {
            Content = JsonContent.Create(new
            {
                sender = new { name = _settings.SenderName, email = _settings.SenderEmail },
                to = recipients.Select(email => new { email }),
                subject,
                htmlContent = htmlBody
            })
        };
        request.Headers.Add("api-key", _settings.BrevoApiKey);

        using var response = await Http.SendAsync(request, cts.Token);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cts.Token);
            throw new HttpRequestException($"Brevo trả về {(int)response.StatusCode}: {body}");
        }
    }

    private async Task SendViaSmtpAsync(List<string> recipients, string subject, string htmlBody, TimeSpan timeout)
    {
        using var message = new MailMessage
        {
            From = new MailAddress(_settings.SenderEmail, _settings.SenderName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };

        foreach (var email in recipients)
            message.To.Add(email);

        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = _settings.EnableSsl,
            Credentials = new NetworkCredential(_settings.SenderEmail, _settings.AppPassword),
            Timeout = (int)timeout.TotalMilliseconds
        };

        // SmtpClient.Timeout không áp dụng cho bản async → tự huỷ để không treo khi cổng SMTP bị chặn (vd: Render Free).
        using var cts = new CancellationTokenSource(timeout);
        await client.SendMailAsync(message, cts.Token);
    }
}

public class EmailConfigurationException : Exception
{
    public EmailConfigurationException(string message) : base(message)
    {
    }
}
