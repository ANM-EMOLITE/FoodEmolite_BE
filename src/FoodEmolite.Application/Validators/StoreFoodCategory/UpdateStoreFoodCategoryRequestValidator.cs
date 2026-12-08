using FluentValidation;
using FoodEmolite.Application.DTOs.StoreFoodCategories;

namespace FoodEmolite.Application.Validators.StoreFoodCategory;

public class UpdateStoreFoodCategoryRequestValidator : AbstractValidator<UpdateStoreFoodCategoryRequest>
{
    public UpdateStoreFoodCategoryRequestValidator()
    {
        RuleFor(x => x.CategoryName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập tên danh mục");
    }
}
