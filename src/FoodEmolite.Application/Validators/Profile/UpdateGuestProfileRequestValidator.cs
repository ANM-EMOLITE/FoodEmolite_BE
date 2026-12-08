using FluentValidation;
using FoodEmolite.Application.DTOs.Profile;

namespace FoodEmolite.Application.Validators.Profile;

public class UpdateGuestProfileRequestValidator : AbstractValidator<UpdateGuestProfileRequestDto>
{
    public UpdateGuestProfileRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.CustomerName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập tên khách hàng")
            .Must(name => name.Trim().Length <= 100).WithMessage("Tên khách hàng tối đa 100 ký tự");
    }
}
