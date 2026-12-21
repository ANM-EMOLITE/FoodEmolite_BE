using FluentValidation;
using FoodEmolite.Application.DTOs.Chatbot;

namespace FoodEmolite.Application.Validators.Chatbot;

public class CustomerChatRequestValidator : AbstractValidator<CustomerChatRequestDto>
{
    public const int MaxMessageLength = 500;

    public CustomerChatRequestValidator()
    {
        RuleFor(x => x.StoreRefCode).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage("Không tìm thấy cửa hàng");
        RuleFor(x => x.Message).Must(message => !string.IsNullOrWhiteSpace(message)).WithMessage("Vui lòng nhập câu hỏi");
        RuleFor(x => x.Message).Must(message => message is null || message.Length <= MaxMessageLength).WithMessage($"Câu hỏi tối đa {MaxMessageLength} ký tự");
        RuleFor(x => x.Cart).Must(cart => cart?.Items is null || (cart.Items.Count <= 100 && cart.Items.All(item => item is null || item.Length <= 500))).WithMessage("Giỏ hàng quá lớn");
    }
}
