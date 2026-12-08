using FluentValidation;
using FoodEmolite.Application.DTOs.Supplier;

namespace FoodEmolite.Application.Validators.Supplier;

public class SaveSupplierRequestValidator : AbstractValidator<SaveSupplierRequestDto>
{
    public SaveSupplierRequestValidator()
    {
        RuleFor(x => x.SupplierName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập tên nhà cung cấp");
    }
}
