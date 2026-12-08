using FluentValidation;
using FoodEmolite.Application.DTOs.PaymentVouchers;

namespace FoodEmolite.Application.Validators.PaymentVoucher;

public class CreatePaymentVoucherRequestValidator : AbstractValidator<CreatePaymentVoucherRequestDto>
{
    public const decimal MaxAmount = 50_000_000;
    public const int MaxReasonLength = 255;

    public CreatePaymentVoucherRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.CustomerRefCode).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage("Vui lòng chọn khách hàng");
        RuleFor(x => x.Amount).Must(amount => amount is > 0 and <= MaxAmount && amount == Math.Truncate(amount))
            .WithMessage($"Số tiền chi phải là số nguyên từ 1đ đến {MaxAmount:N0}đ");
        RuleFor(x => x.Reason).Must(reason => !string.IsNullOrWhiteSpace(reason) && reason.Trim().Length <= MaxReasonLength)
            .WithMessage($"Vui lòng nhập lý do chi (tối đa {MaxReasonLength} ký tự)");
    }
}
