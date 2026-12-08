using FluentValidation;
using FoodEmolite.Application.DTOs.StoreFoodCategories;

namespace FoodEmolite.Application.Validators.StoreFoodCategory;

public class CreateStoreFoodCategoryRequestValidator : AbstractValidator<CreateStoreFoodCategoryRequest>
{
    public CreateStoreFoodCategoryRequestValidator()
    {
        RuleFor(x => x.CategoryName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập tên danh mục");
    }
}
