using FoodEmolite.Shared.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace FoodEmolite.API.Filters;

public class AdminValidationAttribute : TypeFilterAttribute
{
    public AdminValidationAttribute() : base(typeof(AdminValidationFilter))
    {
    }
}

/// <summary>Trang admin đăng nhập bằng tài khoản MusicEmolite nên token được xác thực qua API của Music.</summary>
public class AdminValidationFilter : IAsyncAuthorizationFilter
{
    public const string HttpClientName = "MusicApi";

    private static readonly TimeSpan CacheTime = TimeSpan.FromSeconds(60);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AdminValidationFilter> _logger;

    public AdminValidationFilter(IHttpClientFactory httpClientFactory, IMemoryCache cache, ILogger<AdminValidationFilter> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _logger = logger;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var header = context.HttpContext.Request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : "";

        var status = string.IsNullOrEmpty(token) ? StatusCodes.Status401Unauthorized : await ValidateAsync(token);

        if (status == StatusCodes.Status200OK)
            return;

        context.Result = new ObjectResult(BaseResponse<string>.Fail(status switch
        {
            StatusCodes.Status401Unauthorized => "Bạn chưa đăng nhập hoặc phiên đã hết hạn",
            StatusCodes.Status403Forbidden => "Tài khoản không có quyền quản trị",
            _ => "Không xác thực được quyền quản trị, vui lòng thử lại sau"
        }))
        {
            StatusCode = status
        };
    }

    private async Task<int> ValidateAsync(string token)
    {
        var cacheKey = "admin-token:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        if (_cache.TryGetValue(cacheKey, out int cached))
            return cached;

        int status;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "auth/current-user");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                status = StatusCodes.Status401Unauthorized;
            }
            else if (!response.IsSuccessStatusCode)
            {
                return StatusCodes.Status503ServiceUnavailable;
            }
            else
            {
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

                var role = json.RootElement.TryGetProperty("data", out var data)
                    && data.ValueKind == JsonValueKind.Object
                    && data.TryGetProperty("roleCode", out var roleCode)
                    ? roleCode.GetString()
                    : null;

                status = role?.Contains("ADMIN", StringComparison.OrdinalIgnoreCase) == true
                    ? StatusCodes.Status200OK
                    : StatusCodes.Status403Forbidden;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or FormatException)
        {
            _logger.LogWarning(ex, "Không gọi được API Music để xác thực admin");
            return StatusCodes.Status503ServiceUnavailable;
        }

        if (status == StatusCodes.Status200OK)
            _cache.Set(cacheKey, status, CacheTime);

        return status;
    }
}
