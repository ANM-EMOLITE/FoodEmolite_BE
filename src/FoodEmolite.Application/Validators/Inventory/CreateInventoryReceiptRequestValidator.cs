using FluentValidation;
using FoodEmolite.Application.DTOs.Inventory;

namespace FoodEmolite.Application.Validators.Inventory;

public class CreateInventoryReceiptRequestValidator : AbstractValidator<CreateInventoryReceiptRequestDto>
{
    public CreateInventoryReceiptRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Items).Must(items => items is { Count: > 0 }).WithMessage("Phiếu nhập phải có ít nhất 1 món");
        RuleFor(x => x.Items).Must(items => items.All(x => x.Quantity > 0)).WithMessage("Số lượng nhập phải lớn hơn 0");
        RuleFor(x => x.Items).Must(items => items.All(x => x.UnitCost >= 0)).WithMessage("Giá nhập không được âm");
        RuleFor(x => x.Items).Must(items => items.GroupBy(x => x.StoreFoodId).All(g => g.Count() == 1)).WithMessage("Mỗi món chỉ được xuất hiện 1 lần trong phiếu");
    }
}
