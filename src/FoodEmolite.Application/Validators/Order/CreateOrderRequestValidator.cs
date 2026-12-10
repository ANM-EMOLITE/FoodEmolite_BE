using FluentValidation;
using FoodEmolite.Application.DTOs.Order;

namespace FoodEmolite.Application.Validators.Order;

public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequestDto>
{
    public const int MaxItemNoteLength = 255;

    public CreateOrderRequestValidator()
    {
        RuleForEach(x => x.Items).ChildRules(item =>
            item.RuleFor(x => x.Note).MaximumLength(MaxItemNoteLength).WithMessage($"Ghi chú món tối đa {MaxItemNoteLength} ký tự"));
    }
}
