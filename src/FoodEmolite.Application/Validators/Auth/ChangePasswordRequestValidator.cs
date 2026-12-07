using FluentValidation;
using FoodEmolite.Application.DTOs.Auth;

namespace FoodEmolite.Application.Validators.Auth;

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.OldPassword).Must(password => !string.IsNullOrEmpty(password)).WithMessage("Vui lòng nhập mật khẩu hiện tại");
        RuleFor(x => x.NewPassword).Must(password => !string.IsNullOrEmpty(password) && password.Length is >= 6 and <= 100).WithMessage("Mật khẩu mới phải từ 6 đến 100 ký tự");
        RuleFor(x => x.NewPassword).Must(PasswordRules.IsStrong).WithMessage(PasswordRules.StrongMessage);
        RuleFor(x => x.NewPassword).Must((request, password) => password != request.OldPassword).WithMessage("Mật khẩu mới phải khác mật khẩu hiện tại");
        RuleFor(x => x.ConfirmNewPassword).Must((request, confirm) => confirm == request.NewPassword).WithMessage("Xác nhận mật khẩu mới không khớp");
    }
}
