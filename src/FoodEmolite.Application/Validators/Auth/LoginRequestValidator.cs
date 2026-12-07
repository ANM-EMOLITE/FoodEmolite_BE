using FluentValidation;
using FoodEmolite.Application.DTOs.Auth;

namespace FoodEmolite.Application.Validators.Auth;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Input).Must(input => !string.IsNullOrWhiteSpace(input)).WithMessage("Vui lòng nhập email hoặc tên đăng nhập");
        RuleFor(x => x.Input).Must(input => input.Trim().Length <= 100).WithMessage("Email hoặc tên đăng nhập tối đa 100 ký tự");
        RuleFor(x => x.Password).Must(password => !string.IsNullOrEmpty(password)).WithMessage("Vui lòng nhập mật khẩu");
        RuleFor(x => x.Password).Must(password => password.Length <= 100).WithMessage("Mật khẩu tối đa 100 ký tự");
    }
}
