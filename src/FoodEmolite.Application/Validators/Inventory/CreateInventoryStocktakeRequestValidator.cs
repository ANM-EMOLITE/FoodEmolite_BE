using FluentValidation;
using FoodEmolite.Application.DTOs.Inventory;

namespace FoodEmolite.Application.Validators.Inventory;

public class CreateInventoryStocktakeRequestValidator : AbstractValidator<CreateInventoryStocktakeRequestDto>
{
    public CreateInventoryStocktakeRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Items).Must(items => items is { Count: > 0 }).WithMessage("Phiếu kiểm kho phải có ít nhất 1 món");
        RuleFor(x => x.Items).Must(items => items.All(x => x.ActualQuantity >= 0)).WithMessage("Số lượng thực tế không được âm");
        RuleFor(x => x.Items).Must(items => items.GroupBy(x => x.StoreFoodId).All(g => g.Count() == 1)).WithMessage("Mỗi món chỉ được xuất hiện 1 lần trong phiếu");
    }
}
