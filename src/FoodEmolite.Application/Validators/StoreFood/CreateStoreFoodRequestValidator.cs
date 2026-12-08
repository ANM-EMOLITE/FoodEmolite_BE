using FluentValidation;
using FoodEmolite.Application.DTOs.StoreFood;

namespace FoodEmolite.Application.Validators.StoreFood;

public class CreateStoreFoodRequestValidator : AbstractValidator<CreateStoreFoodRequestDto>
{
    public CreateStoreFoodRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.FoodName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập tên món");
        RuleFor(x => x.StoreFoodCategoryId).GreaterThan(0).WithMessage("Vui lòng chọn danh mục");
        RuleFor(x => x).Must(x => x.Quantity >= 0 && x.Price >= 0 && x.CostPrice >= 0).WithMessage("Giá và số lượng không được âm");
    }
}
