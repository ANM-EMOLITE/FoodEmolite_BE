using System.Text.RegularExpressions;

namespace FoodEmolite.Application.Validators.Auth;

public static class PasswordRules
{
    public const string StrongMessage = "Mật khẩu phải có ít nhất 1 chữ hoa, 1 chữ thường, 1 số và 1 ký tự đặc biệt";

    public static bool IsStrong(string password) =>
        Regex.IsMatch(password, "[A-Z]") && Regex.IsMatch(password, "[a-z]") && Regex.IsMatch(password, "[0-9]") && Regex.IsMatch(password, @"[^a-zA-Z0-9\s]");
}
