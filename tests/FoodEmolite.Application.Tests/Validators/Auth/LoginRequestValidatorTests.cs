using FoodEmolite.Application.DTOs.Auth;
using FoodEmolite.Application.Validators.Auth;

namespace FoodEmolite.Application.Tests.Validators.Auth;

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _validator = new();

    private static LoginRequest Valid() => new() { Input = "khach01", Password = "123456" };

    [Fact]
    public void Valid_request_passes()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Empty_input_fails(string? input)
    {
        var request = Valid();
        request.Input = input!;

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Single(result.Errors);
        Assert.Equal("Vui lòng nhập email hoặc tên đăng nhập", result.Errors[0].ErrorMessage);
    }

    [Fact]
    public void Input_longer_than_100_fails()
    {
        var request = Valid();
        request.Input = new string('a', 101);

        var result = _validator.Validate(request);

        Assert.Equal("Email hoặc tên đăng nhập tối đa 100 ký tự", result.Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Empty_password_fails(string? password)
    {
        var request = Valid();
        request.Password = password!;

        var result = _validator.Validate(request);

        Assert.Equal("Vui lòng nhập mật khẩu", result.Errors[0].ErrorMessage);
    }

    [Fact]
    public void Only_first_error_is_returned()
    {
        var result = _validator.Validate(new LoginRequest());

        Assert.Single(result.Errors);
        Assert.Equal("Vui lòng nhập email hoặc tên đăng nhập", result.Errors[0].ErrorMessage);
    }
}
