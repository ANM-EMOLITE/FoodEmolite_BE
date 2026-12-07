using FoodEmolite.Application.DTOs.Email;

namespace FoodEmolite.Application.ExternalService.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(IEnumerable<string> toEmails, string subject, string htmlBody, IReadOnlyCollection<EmailAttachment>? attachments = null);
}
