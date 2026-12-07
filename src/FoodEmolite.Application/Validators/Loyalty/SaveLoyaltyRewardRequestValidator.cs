using FluentValidation;
using FoodEmolite.Application.DTOs.Loyalty;
using FoodEmolite.Domain.Enums;

namespace FoodEmolite.Application.Validators.Loyalty;

public class SaveLoyaltyRewardRequestValidator : AbstractValidator<SaveLoyaltyRewardRequestDto>
{
    public SaveLoyaltyRewardRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 100)
            .WithMessage("Tên quà bắt buộc và tối đa 100 ký tự");

        RuleFor(x => x.RewardType)
            .IsInEnum()
            .WithMessage("Loại quà không hợp lệ");

        RuleFor(x => x.PointsCost)
            .InclusiveBetween(1, 1_000_000)
            .WithMessage("Số điểm cần đổi phải từ 1 đến 1.000.000");

        RuleFor(x => x.DiscountAmount)
            .Must(amount => amount is > 0 and <= 10_000_000)
            .When(x => x.RewardType == LoyaltyRewardType.Discount)
            .WithMessage("Số tiền giảm phải lớn hơn 0 và tối đa 10.000.000đ");

        RuleFor(x => x.MaxItemPrice)
            .GreaterThan(0)
            .When(x => x.RewardType == LoyaltyRewardType.FreeItem && x.MaxItemPrice != null)
            .WithMessage("Giá trị món tặng tối đa phải lớn hơn 0");

        RuleFor(x => x.BuyQuantity)
            .Must(quantity => quantity is >= 1 and <= 99)
            .When(x => x.RewardType == LoyaltyRewardType.BuyXGetY)
            .WithMessage("Số lượng mua và tặng phải từ 1 đến 99");

        RuleFor(x => x.GetQuantity)
            .Must(quantity => quantity is >= 1 and <= 99)
            .When(x => x.RewardType == LoyaltyRewardType.BuyXGetY)
            .WithMessage("Số lượng mua và tặng phải từ 1 đến 99");
    }
}
