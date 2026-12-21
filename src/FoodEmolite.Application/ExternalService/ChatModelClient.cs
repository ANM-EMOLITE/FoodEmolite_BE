using FoodEmolite.Application.ExternalService.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace FoodEmolite.Application.ExternalService;

/// <summary>
/// Gọi mô hình AI theo chuẩn chat/completions. Mặc định là Gemini; đổi nhà cung cấp bằng cấu hình
/// Chatbot:BaseUrl, Chatbot:Model và Chatbot:ApiKey, không phải sửa code.
/// </summary>
public class ChatModelClient : IChatModelClient
{
    private const string DefaultBaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai";
    private const string DefaultModel = "gemini-3.5-flash-lite";
    private const int MaxOutputTokens = 2048;
    private const int MaxAttempts = 3;

    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(12) };

    private readonly ILogger<ChatModelClient> _logger;
    private readonly string _baseUrl;
    private readonly string _model;
    private readonly string? _apiKey;

    public ChatModelClient(IConfiguration configuration, ILogger<ChatModelClient> logger)
    {
        _logger = logger;
        _baseUrl = (string.IsNullOrWhiteSpace(configuration["Chatbot:BaseUrl"]) ? DefaultBaseUrl : configuration["Chatbot:BaseUrl"]!).TrimEnd('/');
        _model = string.IsNullOrWhiteSpace(configuration["Chatbot:Model"]) ? DefaultModel : configuration["Chatbot:Model"]!;
        _apiKey = configuration["Chatbot:ApiKey"]?.Trim();
    }

    public bool IsConfigured => !string.IsNullOrEmpty(_apiKey);

    public async Task<JsonObject> CompleteAsync(JsonArray messages, JsonArray tools, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["model"] = _model,
            ["messages"] = messages.DeepClone(),
            ["max_tokens"] = MaxOutputTokens
        };

        if (tools.Count > 0)
            body["tools"] = tools.DeepClone();

        try
        {
            using var response = await SendAsync(body.ToJsonString(), cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Mô hình AI trả về {Status}: {Error}", (int)response.StatusCode, content.Length > 500 ? content[..500] : content);
                throw new ChatModelException(response.StatusCode == HttpStatusCode.TooManyRequests
                    ? "Trợ lý AI đang có nhiều người hỏi, bạn đợi một phút rồi thử lại nhé"
                    : "Trợ lý AI đang gặp sự cố, bạn thử lại sau nhé");
            }

            return JsonNode.Parse(content)?["choices"]?[0]?["message"] is JsonObject message
                ? (JsonObject)message.DeepClone()
                : throw new JsonException("Thiếu choices[0].message");
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogError(ex, "Không kết nối được mô hình AI");
            throw new ChatModelException("Không kết nối được trợ lý AI, bạn thử lại sau nhé", ex);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            _logger.LogError(ex, "Mô hình AI trả về dữ liệu không hợp lệ");
            throw new ChatModelException("Trợ lý AI đang gặp sự cố, bạn thử lại sau nhé", ex);
        }
    }

    /// <summary>Gemini thỉnh thoảng báo quá tải (503) hoặc treo trong chốc lát nên thử lại vài lần trước khi báo lỗi cho khách.</summary>
    private async Task<HttpResponseMessage> SendAsync(string body, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/chat/completions")
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            try
            {
                var response = await Http.SendAsync(request, cancellationToken);

                if (response.StatusCode != HttpStatusCode.ServiceUnavailable || attempt == MaxAttempts)
                    return response;

                response.Dispose();
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < MaxAttempts)
            {
                _logger.LogWarning("Mô hình AI không trả lời kịp, thử lại lần {Attempt}", attempt + 1);
            }

            await Task.Delay(TimeSpan.FromSeconds(attempt), cancellationToken);
        }
    }
}

public class ChatModelException : Exception
{
    public ChatModelException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
