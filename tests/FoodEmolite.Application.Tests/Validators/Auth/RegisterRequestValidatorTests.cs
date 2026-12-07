using FoodEmolite.Application.DTOs.Auth;
using FoodEmolite.Application.Validators.Auth;

namespace FoodEmolite.Application.Tests.Validators.Auth;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    private static RegisterRequest Valid() => new() { Username = "khach.01", Email = "khach01@gmail.com", Password = "Abc@123" };

    [Fact]
    public void Valid_request_passes()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Empty_username_fails(string? username)
    {
        var request = Valid();
        request.Username = username!;

        Assert.Equal("Vui lòng nhập tên đăng nhập", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("khach 01")]
    [InlineData("khách01")]
    [InlineData("khach@01")]
    public void Invalid_username_fails(string username)
    {
        var request = Valid();
        request.Username = username;

        Assert.Equal("Tên đăng nhập từ 3 đến 50 ký tự, chỉ gồm chữ không dấu, số, dấu . và _", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Fact]
    public void Username_longer_than_50_fails()
    {
        var request = Valid();
        request.Username = new string('a', 51);

        Assert.False(_validator.Validate(request).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Empty_email_fails(string? email)
    {
        var request = Valid();
        request.Email = email!;

        Assert.Equal("Vui lòng nhập email", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData("khach01")]
    [InlineData("khach01@gmail")]
    [InlineData("khach 01@gmail.com")]
    [InlineData("@gmail.com")]
    public void Invalid_email_fails(string email)
    {
        var request = Valid();
        request.Email = email;

        Assert.Equal("Email không đúng định dạng", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Fact]
    public void Email_longer_than_100_fails()
    {
        var request = Valid();
        request.Email = new string('a', 95) + "@gmail.com";

        Assert.Equal("Email không đúng định dạng", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("")]
    public void Short_password_fails(string password)
    {
        var request = Valid();
        request.Password = password;

        Assert.False(_validator.Validate(request).IsValid);
    }

    [Fact]
    public void Password_longer_than_100_fails()
    {
        var request = Valid();
        request.Password = new string('a', 101);

        Assert.Equal("Mật khẩu phải từ 6 đến 100 ký tự", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData("abc@123")]
    [InlineData("ABC@123")]
    [InlineData("Abc@def")]
    [InlineData("Abc1234")]
    [InlineData("Abc 123")]
    public void Weak_password_fails(string password)
    {
        var request = Valid();
        request.Password = password;

        Assert.Equal("Mật khẩu phải có ít nhất 1 chữ hoa, 1 chữ thường, 1 số và 1 ký tự đặc biệt", _validator.Validate(request).Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData("Abc@123")]
    [InlineData("Xin#Chao2026")]
    [InlineData("P4ss_word")]
    public void Strong_password_passes(string password)
    {
        var request = Valid();
        request.Password = password;

        Assert.True(_validator.Validate(request).IsValid);
    }
}
