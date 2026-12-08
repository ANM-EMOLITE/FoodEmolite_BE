using System.Text.RegularExpressions;
using FoodEmolite.Shared.Common;

namespace FoodEmolite.Application.Validators.Profile;

public static class ProfileRules
{
    private static readonly Regex VnPhoneRegex = new(@"^(0|\+84)\d{9,10}$");
    private static readonly string[] Genders = ["Nam", "Nữ", "Khác"];

    public static string? NormalizePhone(string? phone)
        => string.IsNullOrWhiteSpace(phone) ? null : Regex.Replace(phone, @"[\s.\-]", "");

    public static bool IsValidPhone(string? phone)
    {
        var normalized = NormalizePhone(phone);
        return normalized == null || VnPhoneRegex.IsMatch(normalized);
    }

    public static bool IsValidGender(string? gender) => string.IsNullOrWhiteSpace(gender) || Genders.Contains(gender.Trim());

    public static bool IsValidDateOfBirth(DateOnly? date) => date == null || (date <= DateOnly.FromDateTime(DateTimeHelper.VnNow) && date >= new DateOnly(1900, 1, 1));
}
