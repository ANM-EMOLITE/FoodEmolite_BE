using FoodEmolite.Application.DTOs.Auth;
using FoodEmolite.Application.Validators.Auth;

namespace FoodEmolite.Application.Tests.Validators.Auth;

public class ChangePasswordRequestValidatorTests
{
    private readonly ChangePasswordRequestValidator _validator = new();

    private static ChangePasswordRequest Valid() => new() { OldPassword = "Old@1234", NewPassword = "New@1234", ConfirmNewPassword = "New@1234" };

    [Theory]
    [InlineData("new@1234")]
    [InlineData("NEW@1234")]
    [InlineData("New@abcd")]
    [InlineData("New12345")]
    public void Weak_new_password_fails(string password)
    {
        var request = Valid();
        request.NewPassword = password;
        request.ConfirmNewPassword = password;

        Assert.Equal(PasswordRules.StrongMessage, _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Fact]
    public void Valid_request_passes()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Fact]
    public void Empty_old_password_fails()
    {
        var request = Valid();
        request.OldPassword = "";

        Assert.Equal("Vui lòng nhập mật khẩu hiện tại", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    public void Short_new_password_fails(string? password)
    {
        var request = Valid();
        request.NewPassword = password!;
        request.ConfirmNewPassword = password!;

        Assert.Equal("Mật khẩu mới phải từ 6 đến 100 ký tự", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Fact]
    public void New_password_same_as_old_fails()
    {
        var request = Valid();
        request.NewPassword = request.OldPassword;
        request.ConfirmNewPassword = request.OldPassword;

        Assert.Equal("Mật khẩu mới phải khác mật khẩu hiện tại", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Fact]
    public void Confirm_mismatch_fails()
    {
        var request = Valid();
        request.ConfirmNewPassword = "New@1235";

        Assert.Equal("Xác nhận mật khẩu mới không khớp", _validator.Validate(request).Errors[0].ErrorMessage);
    }
}
