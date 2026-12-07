using System.Text.RegularExpressions;
using FluentValidation;
using FoodEmolite.Application.DTOs.Auth;

namespace FoodEmolite.Application.Validators.Auth;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Username).Must(username => !string.IsNullOrWhiteSpace(username)).WithMessage("Vui lòng nhập tên đăng nhập");
        RuleFor(x => x.Username).Must(username => Regex.IsMatch(username, "^[a-zA-Z0-9._]{3,50}$")).WithMessage("Tên đăng nhập từ 3 đến 50 ký tự, chỉ gồm chữ không dấu, số, dấu . và _");
        RuleFor(x => x.Email).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage("Vui lòng nhập email");
        RuleFor(x => x.Email).Must(email => email.Length <= 100 && Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$")).WithMessage("Email không đúng định dạng");
        RuleFor(x => x.Password).Must(password => !string.IsNullOrEmpty(password)).WithMessage("Vui lòng nhập mật khẩu");
        RuleFor(x => x.Password).Must(password => password.Length is >= 6 and <= 100).WithMessage("Mật khẩu phải từ 6 đến 100 ký tự");
        RuleFor(x => x.Password).Must(PasswordRules.IsStrong).WithMessage(PasswordRules.StrongMessage);
    }
}
