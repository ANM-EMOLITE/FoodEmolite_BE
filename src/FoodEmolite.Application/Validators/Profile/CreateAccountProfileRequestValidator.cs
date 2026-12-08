using FluentValidation;
using FoodEmolite.Application.DTOs.Profile;

namespace FoodEmolite.Application.Validators.Profile;

public class CreateAccountProfileRequestValidator : AbstractValidator<CreateAccountProfileRequestDto>
{
    public CreateAccountProfileRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.FullName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập họ tên")
            .Must(name => name.Trim().Length <= 100).WithMessage("Họ tên tối đa 100 ký tự");
        RuleFor(x => x.PhoneNumber).Must(ProfileRules.IsValidPhone).WithMessage("Số điện thoại không hợp lệ");
        RuleFor(x => x.Gender).Must(ProfileRules.IsValidGender).WithMessage("Giới tính chỉ được là Nam, Nữ hoặc Khác");
        RuleFor(x => x.DateOfBirth).Must(ProfileRules.IsValidDateOfBirth).WithMessage("Ngày sinh không hợp lệ");
        RuleFor(x => x.Address).Must(address => (address?.Trim().Length ?? 0) <= 255).WithMessage("Địa chỉ tối đa 255 ký tự");
    }
}
