namespace FoodEmolite.Application.ExternalService.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(IEnumerable<string> toEmails, string subject, string htmlBody);
}
