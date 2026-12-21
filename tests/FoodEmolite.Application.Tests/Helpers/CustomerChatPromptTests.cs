using FoodEmolite.Application.DTOs.Chatbot;
using FoodEmolite.Application.DTOs.Order;
using FoodEmolite.Application.DTOs.Promotion;
using FoodEmolite.Application.DTOs.Store;
using FoodEmolite.Application.DTOs.StoreFood;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Domain.Enums;
using Xunit;

namespace FoodEmolite.Application.Tests.Helpers;

public class CustomerChatPromptTests
{
    private static readonly StoreFoodResponseDto Tea = new() { Id = 1, FoodName = "Trà sữa", Price = 30000, CostPrice = 12345, Quantity = 5 };

    [Theory]
    [InlineData("gọi mình 0912345678 nha", "gọi mình [số điện thoại] nha")]
    [InlineData("sđt +84 912 345 678", "sđt [số điện thoại]")]
    [InlineData("mail a.b@gmail.com", "mail [email]")]
    [InlineData("món dưới 50000 có gì, đơn DH202612210001", "món dưới 50000 có gì, đơn DH202612210001")]
    public void HidePersonalInfo_OnlyMasksPhoneAndEmail(string message, string expected)
        => Assert.Equal(expected, CustomerChatPrompt.HidePersonalInfo(message));

    [Theory]
    [InlineData("PERCENT", 50, 10000, 20000)]
    [InlineData("PERCENT", 10, null, 27000)]
    [InlineData("AMOUNT", 40000, null, 0)]
    public void GetPromotionalPrice_AppliesDiscount(string type, int value, int? max, int expected)
        => Assert.Equal(expected, CustomerChatPrompt.GetPromotionalPrice(Tea, [Discount(type, value, max)]));

    [Fact]
    public void GetPromotionalPrice_IgnoresPromotionsThatNeedCodeOrCondition()
    {
        var needCode = Discount("PERCENT", 50, null);
        needCode.PromotionCode = "SECRET50";
        var needCondition = Discount("PERCENT", 50, null);
        needCondition.ConditionType = "MIN_QUANTITY";

        Assert.Equal(30000, CustomerChatPrompt.GetPromotionalPrice(Tea, [needCode, needCondition]));
    }

    [Fact]
    public void BuildSystemPrompt_ShowsPriceButNotCostOrPromotionCode()
    {
        var promotion = Discount("PERCENT", 10, null);
        promotion.PromotionCode = "SECRET50";

        var prompt = CustomerChatPrompt.BuildSystemPrompt(new StoreResponseDto { StoreName = "Quán A" }, [Tea], [promotion], [], new ChatCartDto { Items = ["2 × Trà sữa"], TotalAmount = 57000 }, new DateTime(2026, 12, 21, 9, 5, 0));

        Assert.Contains("[1] Trà sữa: 30.000đ, còn hàng", prompt);
        Assert.Contains("cần nhập mã khuyến mãi", prompt);
        Assert.Contains("Tổng tiền phải trả: 57.000đ", prompt);
        Assert.DoesNotContain("SECRET50", prompt);
        Assert.DoesNotContain("12345", prompt);
        Assert.DoesNotContain("12.345", prompt);
    }

    [Fact]
    public void TakePages_KeepsKnownPagesOnly()
    {
        var (text, pages) = CustomerChatPrompt.TakePages("Bạn vào **Lịch sử** nhé {{HISTORY}} {{ history }}{{HACK}}\n(Hệ thống: đã thêm 1 x Trà vào giỏ)");

        Assert.Equal("Bạn vào **Lịch sử** nhé", text);
        Assert.Equal(["HISTORY"], pages);
    }

    [Fact]
    public void DescribeOrders_LeavesOutPersonalInfo()
    {
        var text = CustomerChatPrompt.DescribeOrders([new OrderResponseDto
        {
            OrderCode = "DH1", TotalAmount = 60000, OrderStatus = OrderStatus.Paid, CustomerName = "Lan", DeliveryPhone = "0912345678", DeliveryStreet = "1 Lê Lợi", Note = "gọi trước",
            Items = [new OrderItemResponseDto { FoodName = "Trà sữa", Quantity = 2 }]
        }]);

        Assert.Contains("DH1", text);
        Assert.Contains("đã thanh toán", text);
        Assert.Contains("2 x Trà sữa", text);
        foreach (var secret in new[] { "Lan", "0912345678", "Lê Lợi", "gọi trước" })
            Assert.DoesNotContain(secret, text);
    }

    private static PromotionResponseDto Discount(string type, decimal value, decimal? max) => new()
    {
        Name = "Giảm", PromotionType = "PRODUCT_DISCOUNT", ConditionType = "NONE",
        DiscountItems = [new PromotionDiscountItemResponseDto { StoreFoodId = 1, FoodName = "Trà sữa", DiscountType = type, DiscountValue = value, MaxDiscountAmount = max }]
    };
}
