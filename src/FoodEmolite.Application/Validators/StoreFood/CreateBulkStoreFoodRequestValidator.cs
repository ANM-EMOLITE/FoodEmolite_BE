using FluentValidation;
using FoodEmolite.Application.DTOs.StoreFood;

namespace FoodEmolite.Application.Validators.StoreFood;

public class CreateBulkStoreFoodRequestValidator : AbstractValidator<CreateBulkStoreFoodRequestDto>
{
    public CreateBulkStoreFoodRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.StoreFoodCategoryId).GreaterThan(0).WithMessage("Vui lòng chọn danh mục");
        RuleFor(x => x.FoodNames).Must(names => names != null && names.Any(x => !string.IsNullOrWhiteSpace(x))).WithMessage("Danh sách món không được để trống");
    }
}
