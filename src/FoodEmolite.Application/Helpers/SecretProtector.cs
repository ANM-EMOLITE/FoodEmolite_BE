using System.Security.Cryptography;
using System.Text;

namespace FoodEmolite.Application.Helpers;

/// <summary>Mã hoá chuỗi bí mật trước khi lưu DB (AES-GCM).</summary>
public static class SecretProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public static string Protect(string text, string secretKey)
    {
        var plain = Encoding.UTF8.GetBytes(text);
        var data = new byte[NonceSize + TagSize + plain.Length];
        var nonce = data.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(SHA256.HashData(Encoding.UTF8.GetBytes(secretKey)), TagSize);
        aes.Encrypt(nonce, plain, data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize));

        return Convert.ToBase64String(data);
    }

    public static string? Unprotect(string text, string secretKey)
    {
        try
        {
            var data = Convert.FromBase64String(text);
            var plain = new byte[data.Length - NonceSize - TagSize];

            using var aes = new AesGcm(SHA256.HashData(Encoding.UTF8.GetBytes(secretKey)), TagSize);
            aes.Decrypt(data.AsSpan(0, NonceSize), data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), plain);

            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or OverflowException)
        {
            return null;
        }
    }
}
