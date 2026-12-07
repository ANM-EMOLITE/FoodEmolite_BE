using FoodEmolite.Application.DTOs.Loyalty;
using FoodEmolite.Application.Validators.Loyalty;
using FoodEmolite.Domain.Enums;

namespace FoodEmolite.Application.Tests.Validators;

public class SaveLoyaltyRewardRequestValidatorTests
{
    private readonly SaveLoyaltyRewardRequestValidator _validator = new();

    private static SaveLoyaltyRewardRequestDto ValidFreeItem() => new()
    {
        Name = "Tặng 1 ly trà sữa",
        RewardType = LoyaltyRewardType.FreeItem,
        PointsCost = 1000
    };

    [Fact]
    public void Valid_free_item_passes()
    {
        var result = _validator.Validate(ValidFreeItem());

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Empty_name_fails(string? name)
    {
        var request = ValidFreeItem();
        request.Name = name!;

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Equal("Tên quà bắt buộc và tối đa 100 ký tự", result.Errors[0].ErrorMessage);
    }

    [Fact]
    public void Name_longer_than_100_fails()
    {
        var request = ValidFreeItem();
        request.Name = new string('a', 101);

        Assert.False(_validator.Validate(request).IsValid);
    }

    [Fact]
    public void Unknown_reward_type_fails()
    {
        var request = ValidFreeItem();
        request.RewardType = (LoyaltyRewardType)99;

        var result = _validator.Validate(request);

        Assert.Equal("Loại quà không hợp lệ", Assert.Single(result.Errors).ErrorMessage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_000_001)]
    public void Points_cost_out_of_range_fails(int pointsCost)
    {
        var request = ValidFreeItem();
        request.PointsCost = pointsCost;

        Assert.False(_validator.Validate(request).IsValid);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(10_000_001, false)]
    [InlineData(10_000, true)]
    public void Discount_requires_amount_in_range(int? amount, bool expected)
    {
        var request = ValidFreeItem();
        request.RewardType = LoyaltyRewardType.Discount;
        request.DiscountAmount = amount;

        Assert.Equal(expected, _validator.Validate(request).IsValid);
    }

    [Fact]
    public void Missing_values_return_vietnamese_messages()
    {
        var discount = ValidFreeItem();
        discount.RewardType = LoyaltyRewardType.Discount;

        var buyXGetY = ValidFreeItem();
        buyXGetY.RewardType = LoyaltyRewardType.BuyXGetY;

        Assert.Equal("Số tiền giảm phải lớn hơn 0 và tối đa 10.000.000đ", _validator.Validate(discount).Errors[0].ErrorMessage);
        Assert.Equal("Số lượng mua và tặng phải từ 1 đến 99", _validator.Validate(buyXGetY).Errors[0].ErrorMessage);
    }

    [Fact]
    public void Discount_amount_is_ignored_for_other_types()
    {
        var request = ValidFreeItem();
        request.DiscountAmount = 0;

        Assert.True(_validator.Validate(request).IsValid);
    }

    [Theory]
    [InlineData(1, 2, true)]
    [InlineData(0, 2, false)]
    [InlineData(1, 100, false)]
    [InlineData(null, 1, false)]
    public void Buy_x_get_y_requires_quantities_1_to_99(int? buy, int? get, bool expected)
    {
        var request = ValidFreeItem();
        request.RewardType = LoyaltyRewardType.BuyXGetY;
        request.BuyQuantity = buy;
        request.GetQuantity = get;

        Assert.Equal(expected, _validator.Validate(request).IsValid);
    }
}
