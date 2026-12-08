using FluentValidation;
using FoodEmolite.Application.DTOs.Order;

namespace FoodEmolite.Application.Validators.Order;

public class UpdatePayLaterPriceRequestValidator : AbstractValidator<UpdatePayLaterPriceRequestDto>
{
    public UpdatePayLaterPriceRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Items).Must(items => items is { Count: > 0 }).WithMessage("Danh sách món không được để trống");
        RuleFor(x => x.Items).Must(items => items.All(x => x.UnitPrice >= 0)).WithMessage("Giá không được âm");
    }
}
