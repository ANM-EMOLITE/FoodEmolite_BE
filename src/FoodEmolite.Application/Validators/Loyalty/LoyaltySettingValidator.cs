using FluentValidation;
using FoodEmolite.Application.DTOs.Loyalty;

namespace FoodEmolite.Application.Validators.Loyalty;

public class LoyaltySettingValidator : AbstractValidator<LoyaltySettingDto>
{
    public const int MaxPoints = 10_000;

    public LoyaltySettingValidator()
    {
        RuleFor(x => x).Must(x => new[] { x.OrderPoints, x.ReviewPoints, x.ReviewImagePoints }.All(p => p is >= 0 and <= MaxPoints))
            .WithMessage($"Số điểm cộng phải từ 0 đến {MaxPoints:N0}");
    }
}
