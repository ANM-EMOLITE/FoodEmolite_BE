using System.Text.RegularExpressions;
using FluentValidation;
using FoodEmolite.Application.DTOs.Staff;
using FoodEmolite.Application.Validators.Auth;
using FoodEmolite.Application.Validators.Profile;

namespace FoodEmolite.Application.Validators.Staff;

public class SaveStoreStaffRequestValidator : AbstractValidator<SaveStoreStaffRequestDto>
{
    public SaveStoreStaffRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.FullName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập họ tên");
        RuleFor(x => x.FullName).Must(name => name.Trim().Length <= 100).WithMessage("Họ tên tối đa 100 ký tự");
        RuleFor(x => x.PhoneNumber).Must(ProfileRules.IsValidPhone).WithMessage("Số điện thoại không đúng định dạng");
        RuleFor(x => x.Email).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage("Vui lòng nhập email");
        RuleFor(x => x.Email).Must(email => email.Trim().Length <= 100 && Regex.IsMatch(email.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$")).WithMessage("Email không đúng định dạng");
        RuleFor(x => x.Password).Must(password => string.IsNullOrEmpty(password) || password.Length is >= 6 and <= 100).WithMessage("Mật khẩu phải từ 6 đến 100 ký tự");
        RuleFor(x => x.Password).Must(password => string.IsNullOrEmpty(password) || PasswordRules.IsStrong(password)).WithMessage(PasswordRules.StrongMessage);
        RuleFor(x => x.RoleId).Must(id => id > 0).WithMessage("Vui lòng chọn vai trò");
    }
}
