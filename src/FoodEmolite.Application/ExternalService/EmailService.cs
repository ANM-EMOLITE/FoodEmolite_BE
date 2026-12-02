using FoodEmolite.Application.DTOs.Email;
using FoodEmolite.Application.ExternalService.Interfaces;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace FoodEmolite.Application.ExternalService;

public class EmailService : IEmailService
{
    private readonly EmailSettingsDto _settings;

    public EmailService(IOptions<EmailSettingsDto> options)
    {
        _settings = options.Value;
    }

    public async Task SendEmailAsync(IEnumerable<string> toEmails, string subject, string htmlBody)
    {
        var recipients = toEmails.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();

        if (recipients.Count == 0)
            throw new InvalidOperationException("Chưa cấu hình email người nhận");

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
            Credentials = new NetworkCredential(_settings.SenderEmail, _settings.AppPassword)
        };

        await client.SendMailAsync(message);
    }
}
