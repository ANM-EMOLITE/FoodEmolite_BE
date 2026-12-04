using FoodEmolite.Application.DTOs.SePay;
using FoodEmolite.Application.ExternalService.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace FoodEmolite.Application.ExternalService;

public class SePayClient : ISePayClient
{
    private const string DefaultBaseUrl = "https://my.sepay.vn/userapi";
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };

    private readonly ILogger<SePayClient> _logger;
    private readonly string _baseUrl;

    public SePayClient(IConfiguration configuration, ILogger<SePayClient> logger)
    {
        _logger = logger;
        _baseUrl = (string.IsNullOrWhiteSpace(configuration["SePay:BaseUrl"]) ? DefaultBaseUrl : configuration["SePay:BaseUrl"]!).TrimEnd('/');
    }

    public async Task<List<SePayTransactionDto>> GetTransactionsAsync(string apiToken, DateTime fromDate, DateTime toDate)
    {
        var from = Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture));
        var to = Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture));

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/transactions/list?transaction_date_min={from}&transaction_date_max={to}&limit=5000");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiToken);

        try
        {
            using var response = await Http.SendAsync(request);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new SePayException("API Token SePay không đúng hoặc đã bị khoá");

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new SePayException("SePay đang giới hạn lượt gọi, vui lòng thử lại sau vài giây");

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("SePay trả về {Status}", (int)response.StatusCode);
                throw new SePayException($"SePay từ chối yêu cầu ({(int)response.StatusCode})");
            }

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            if (!document.RootElement.TryGetProperty("transactions", out var transactions) || transactions.ValueKind != JsonValueKind.Array)
                throw new SePayException("SePay trả về dữ liệu không hợp lệ");

            return transactions.EnumerateArray().Select(x =>
            {
                var amountIn = GetAmount(x, "amount_in");

                return new SePayTransactionDto
                {
                    TransactionId = GetText(x, "id") ?? string.Empty,
                    Gateway = GetText(x, "bank_brand_name"),
                    AccountNumber = GetText(x, "account_number"),
                    Amount = amountIn > 0 ? amountIn : -GetAmount(x, "amount_out"),
                    Content = GetText(x, "transaction_content"),
                    ReferenceCode = GetText(x, "reference_number"),
                    TransactionDate = DateTime.TryParse(GetText(x, "transaction_date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : fromDate
                };
            }).ToList();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new SePayException("Không kết nối được SePay", ex);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw new SePayException("SePay trả về dữ liệu không hợp lệ", ex);
        }
    }

    private static string? GetText(JsonElement json, string name)
        => json.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.String or JsonValueKind.Number ? value.ToString() : null;

    private static decimal GetAmount(JsonElement json, string name)
        => decimal.TryParse(GetText(json, name), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ? amount : 0;
}

public class SePayException : Exception
{
    public SePayException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
