using FoodEmolite.Application.DTOs.Chatbot;
using FoodEmolite.Application.DTOs.Order;
using FoodEmolite.Application.DTOs.Promotion;
using FoodEmolite.Application.DTOs.StoreFood;
using FoodEmolite.Application.ExternalService;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace FoodEmolite.Application.Services;

public class CustomerChatbotService : ICustomerChatbotService
{
    private const int MaxInlineFoods = 80;
    private const int MaxSearchFoods = 20;
    private const int MaxOrders = 5;
    private const int MaxPayments = 3;
    private const int MaxModelCalls = 4;
    private const int MaxHistoryMessages = 10;
    private const int MaxMessagesPerMinute = 10;
    private const int DefaultDailyModelCalls = 450;
    private const string SearchMenu = "search_menu";
    private const string AddToCart = "add_to_cart";
    private const string ShowPaymentQr = "show_payment_qr";

    private static readonly TimeSpan ConversationLifetime = TimeSpan.FromMinutes(30);

    private readonly IChatModelClient _model;
    private readonly IStoreService _storeService;
    private readonly IStoreFoodService _storeFoodService;
    private readonly IPromotionService _promotionService;
    private readonly IOrderService _orderService;
    private readonly IProfileService _profileService;
    private readonly IMemoryCache _cache;
    private readonly int _dailyModelCalls;

    public CustomerChatbotService(
        IChatModelClient model,
        IStoreService storeService,
        IStoreFoodService storeFoodService,
        IPromotionService promotionService,
        IOrderService orderService,
        IProfileService profileService,
        IMemoryCache cache,
        IConfiguration configuration)
    {
        _model = model;
        _storeService = storeService;
        _storeFoodService = storeFoodService;
        _promotionService = promotionService;
        _orderService = orderService;
        _profileService = profileService;
        _cache = cache;
        _dailyModelCalls = int.TryParse(configuration["Chatbot:DailyModelCalls"], out var limit) ? limit : DefaultDailyModelCalls;
    }

    public bool IsEnabled => _model.IsConfigured;

    public async Task<BaseResponse<CustomerChatResponseDto>> SendAsync(CustomerChatRequestDto request, long? currentUserId, string clientIp, CancellationToken cancellationToken)
    {
        if (!_model.IsConfigured)
            return BaseResponse<CustomerChatResponseDto>.Fail("Trợ lý AI chưa được bật");

        if (!TryUse($"chatbot:ip:{clientIp}", MaxMessagesPerMinute, TimeSpan.FromMinutes(1)))
            return BaseResponse<CustomerChatResponseDto>.Fail("Bạn nhắn hơi nhanh, đợi một phút rồi hỏi tiếp nhé");

        var store = (await _storeService.GetByRefCodeAsync(request.StoreRefCode)).Data;

        if (store is null || !store.IsApproved)
            return BaseResponse<CustomerChatResponseDto>.Fail("Không tìm thấy cửa hàng");

        var promotions = (await _promotionService.GetActiveByStoreRefCodeAsync(store.RefCode)).Data ?? [];
        var menu = await GetFoodsAsync(store.RefCode, null, MaxInlineFoods);
        var isLongMenu = menu.TotalRecords > MaxInlineFoods;

        var customer = new ChatCustomer(store.RefCode, request.DeviceId, currentUserId);
        var orders = (await GetOrdersAsync(customer)).ToList();

        var conversationId = Guid.TryParse(request.ConversationId, out var id) ? id : Guid.NewGuid();
        var historyKey = $"chatbot:conversation:{store.RefCode}:{conversationId}";
        var history = _cache.Get<List<ChatTurn>>(historyKey) ?? [];
        var question = CustomerChatPrompt.HidePersonalInfo(request.Message.Trim());

        var messages = new JsonArray
        {
            Message("system", CustomerChatPrompt.BuildSystemPrompt(store, isLongMenu ? null : menu.Items!.ToList(), promotions, orders.Take(MaxOrders).ToList(), request.Cart, DateTimeHelper.VnNow))
        };

        foreach (var turn in history)
            messages.Add(Message(turn.Role, turn.Text));

        messages.Add(Message("user", question));
        history = [.. history, new ChatTurn("user", question)];

        try
        {
            var response = new CustomerChatResponseDto { ConversationId = conversationId.ToString() };
            var reply = await GetReplyAsync(messages, BuildTools(isLongMenu), call => RunToolAsync(call, store.RefCode, orders, promotions, response), cancellationToken);

            (response.Reply, response.Pages) = CustomerChatPrompt.TakePages(reply);

            history = [.. history, new ChatTurn("assistant", response.Reply + DescribeDone(response))];

            return BaseResponse<CustomerChatResponseDto>.Success(response);
        }
        catch (ChatModelException ex)
        {
            return BaseResponse<CustomerChatResponseDto>.Fail(ex.Message);
        }
        finally
        {
            // Tin bị lỗi vẫn được nhớ để câu sau của khách không bị hiểu nhầm.
            _cache.Set(historyKey, history.TakeLast(MaxHistoryMessages).ToList(), new MemoryCacheEntryOptions { SlidingExpiration = ConversationLifetime });
        }
    }

    private async Task<string> GetReplyAsync(JsonArray messages, JsonArray tools, Func<JsonObject, Task<string>> runTool, CancellationToken cancellationToken)
    {
        for (var call = 1; call <= MaxModelCalls; call++)
        {
            // Hạn mức miễn phí của Gemini tính lại lúc 0h giờ Thái Bình Dương.
            if (!TryUse($"chatbot:daily:{DateTime.UtcNow.AddHours(-8):yyyyMMdd}", _dailyModelCalls, TimeSpan.FromDays(1)))
                throw new ChatModelException("Trợ lý AI đã hết lượt trả lời hôm nay, bạn liên hệ cửa hàng giúp mình nhé");

            // Lượt cuối không cho gọi công cụ nữa để chắc chắn có câu trả lời.
            var answer = await _model.CompleteAsync(messages, call == MaxModelCalls ? [] : tools, cancellationToken);

            if (answer["tool_calls"] is not JsonArray { Count: > 0 } toolCalls)
            {
                var text = (answer["content"] as JsonValue)?.ToString().Trim();
                return string.IsNullOrEmpty(text) ? "Mình chưa trả lời được câu này, bạn hỏi lại cách khác hoặc liên hệ cửa hàng nhé." : text;
            }

            // Giữ nguyên tin của mô hình: Gemini bắt buộc gửi lại chữ ký kèm trong tool_calls.
            messages.Add(answer);

            foreach (var toolCall in toolCalls.OfType<JsonObject>())
                messages.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = toolCall["id"]?.ToString(),
                    ["content"] = await runTool(toolCall)
                });
        }

        throw new ChatModelException("Trợ lý AI đang gặp sự cố, bạn thử lại sau nhé");
    }

    /// <summary>Cửa hàng và khách luôn lấy từ request, không nhận từ mô hình, để không tra được dữ liệu của người khác.</summary>
    private async Task<string> RunToolAsync(JsonObject toolCall, string storeRefCode, List<OrderResponseDto> orders, List<PromotionResponseDto> promotions, CustomerChatResponseDto response)
    {
        var arguments = ReadArguments(toolCall["function"]?["arguments"]?.ToString());

        switch (toolCall["function"]?["name"]?.ToString())
        {
            case SearchMenu:
                var foods = await GetFoodsAsync(storeRefCode, arguments["keyword"]?.ToString(), MaxSearchFoods);
                return $"Tìm thấy {foods.TotalRecords} món.\n{CustomerChatPrompt.DescribeFoods(foods.Items!.ToList(), promotions)}";

            case AddToCart:
                return await AddToCartAsync(arguments["items"] as JsonArray ?? [], storeRefCode, response);

            case ShowPaymentQr:
                return await ShowPaymentQrAsync(arguments["order_code"]?.ToString(), orders, response);

            default:
                return "Không có công cụ này.";
        }
    }

    /// <summary>Ghi lại việc đã làm vào lịch sử để mô hình không làm lại ở tin sau.</summary>
    private static string DescribeDone(CustomerChatResponseDto response)
    {
        var done = response.CartItems.Select(x => $"đã thêm {x.Quantity} x {x.Food.FoodName} vào giỏ")
            .Concat(response.Payments.Select(x => $"đã hiện mã QR đơn {x.OrderCode}"))
            .ToList();

        return done.Count == 0 ? string.Empty : $"\n(Hệ thống: {string.Join(", ", done)})";
    }

    private async Task<string> AddToCartAsync(JsonArray items, string storeRefCode, CustomerChatResponseDto response)
    {
        var results = new List<string>();

        foreach (var item in items.OfType<JsonObject>().Take(MaxSearchFoods))
        {
            var food = (await _storeFoodService.GetDetailAsync(ReadNumber(item["food_id"]) ?? 0)).Data;

            if (food is null || food.StoreRefCode != storeRefCode || !food.IsAvailable)
            {
                results.Add("Chưa thêm: không có món này trong thực đơn.");
                continue;
            }

            var quantity = (int)Math.Clamp(ReadNumber(item["quantity"]) ?? 1, 1, int.MaxValue);
            var inCart = response.CartItems.Where(x => x.Food.Id == food.Id).Sum(x => x.Quantity);

            if (quantity > food.Quantity - inCart)
            {
                results.Add(food.Quantity <= 0 ? $"Chưa thêm {food.FoodName}: đã hết hàng." : $"Chưa thêm {food.FoodName}: chỉ còn {food.Quantity} phần.");
                continue;
            }

            var requestedIds = (item["option_ids"] as JsonArray ?? []).Select(ReadNumber).ToHashSet();
            var options = food.OptionGroups
                .Select(group => (Group: group, Option: group.Options.FirstOrDefault(x => x.IsAvailable && requestedIds.Contains(x.Id))))
                .ToList();
            var missing = options.FirstOrDefault(x => x.Group.IsRequired && x.Option is null).Group;

            if (missing != null)
            {
                results.Add($"Chưa thêm {food.FoodName}: khách cần chọn {missing.GroupName} ({string.Join(", ", missing.Options.Where(x => x.IsAvailable).Select(x => x.OptionName))}).");
                continue;
            }

            var chosen = options.Where(x => x.Option != null).Select(x => x.Option!).ToList();
            response.CartItems.Add(new ChatCartItemDto { Food = food, Quantity = quantity, OptionIds = chosen.Select(x => x.Id).ToList() });
            results.Add($"Đã thêm vào giỏ {quantity} x {food.FoodName}{(chosen.Count > 0 ? $" ({string.Join(", ", chosen.Select(x => x.OptionName))})" : "")}.");
        }

        return results.Count == 0 ? "Chưa thêm món nào." : string.Join("\n", results);
    }

    private async Task<string> ShowPaymentQrAsync(string? orderCode, List<OrderResponseDto> orders, CustomerChatResponseDto response)
    {
        var unpaid = orders.Where(x => x.OrderStatus == OrderStatus.Unpaid && x.PaymentMethod != "CASH").ToList();

        if (!string.IsNullOrWhiteSpace(orderCode))
            unpaid = unpaid.Where(x => string.Equals(x.OrderCode, orderCode.Trim().TrimStart('#'), StringComparison.OrdinalIgnoreCase)).ToList();

        if (unpaid.Count == 0)
            return "KHÔNG gửi được mã QR vì khách không có đơn chuyển khoản nào đang chờ thanh toán. Hãy nói rõ điều này với khách.";

        var results = new List<string>();

        foreach (var order in unpaid.Take(MaxPayments).Where(order => response.Payments.All(x => x.OrderCode != order.OrderCode)))
        {
            var payment = await _profileService.GetStorePaymentInfoAsync(order.OrderCode);

            if (payment.Data is null)
            {
                results.Add($"Đơn {order.OrderCode}: chưa tạo được mã QR, khách liên hệ cửa hàng.");
                continue;
            }

            response.Payments.Add(new ChatPaymentDto
            {
                OrderCode = order.OrderCode,
                CreatedAt = order.CreatedAt,
                Items = order.Items.Select(x => $"{x.Quantity} × {x.FoodName}").ToList(),
                PaymentInfo = payment.Data
            });
            results.Add($"Đã hiện mã QR của đơn {order.OrderCode}, số tiền {CustomerChatPrompt.Money(order.TotalAmount)}.");
        }

        return string.Join("\n", results);
    }

    private async Task<IEnumerable<OrderResponseDto>> GetOrdersAsync(ChatCustomer customer)
    {
        var orders = customer.AccountId.HasValue
            ? await _orderService.GetMyOrdersAsync(customer.AccountId.Value, 1, 20)
            : await _orderService.GetGuestOrdersAsync(customer.DeviceId ?? string.Empty, 1, 20);

        return orders.Items!.Where(x => x.StoreRefCode == customer.StoreRefCode);
    }

    private Task<BaseTableResponse<StoreFoodResponseDto>> GetFoodsAsync(string storeRefCode, string? keyword, int pageSize)
        => _storeFoodService.GetByStoreRefCodeAsync(new BaseSearchRequest<GetStoreFoodsRequest>
        {
            Page = 1,
            PageSize = pageSize,
            SearchParams = new GetStoreFoodsRequest { StoreRefCode = storeRefCode, IsAvailable = true, Keyword = keyword }
        });

    private bool TryUse(string key, int limit, TimeSpan period)
    {
        var counter = _cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = period;
            return new UsageCounter();
        })!;

        return Interlocked.Increment(ref counter.Count) <= limit;
    }

    private static JsonObject ReadArguments(string? arguments)
    {
        try
        {
            return JsonNode.Parse(string.IsNullOrWhiteSpace(arguments) ? "{}" : arguments) as JsonObject ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>Mô hình có lúc trả số dạng chuỗi hoặc 2.0.</summary>
    private static long? ReadNumber(JsonNode? value)
        => decimal.TryParse(value?.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var number) && Math.Abs(number) <= int.MaxValue ? (long)number : null;

    private static JsonObject Message(string role, string content) => new() { ["role"] = role, ["content"] = content };

    private static JsonArray BuildTools(bool canSearchMenu)
    {
        var tools = new JsonArray
        {
            Tool(ShowPaymentQr, "Hiện mã QR thanh toán của các đơn chuyển khoản chưa trả ngay trong khung chat.", new JsonObject
            {
                ["order_code"] = new JsonObject { ["type"] = "string", ["description"] = "Mã đơn khách nhắc tới. Để trống để hiện mọi đơn đang chờ thanh toán." }
            }),
            Tool(AddToCart, "Bỏ món vào giỏ hàng của khách. Khách tự xác nhận đặt đơn sau đó.", new JsonObject
            {
                ["items"] = new JsonObject
                {
                    ["type"] = "array",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject
                        {
                            ["food_id"] = new JsonObject { ["type"] = "integer", ["description"] = "Số trong ngoặc vuông trước tên món" },
                            ["quantity"] = new JsonObject { ["type"] = "integer" },
                            ["option_ids"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "integer" }, ["description"] = "Số trong ngoặc vuông trước lựa chọn khách đã chọn" }
                        },
                        ["required"] = new JsonArray("food_id", "quantity")
                    }
                }
            }, "items")
        };

        if (canSearchMenu)
            tools.Add(Tool(SearchMenu, "Tìm món theo tên trong thực đơn, trả về giá, khuyến mãi, tình trạng còn hàng và các lựa chọn.", new JsonObject
            {
                ["keyword"] = new JsonObject { ["type"] = "string", ["description"] = "Một từ có trong tên món, có dấu, ví dụ: trà. Để trống để xem các món mới nhất." }
            }));

        return tools;
    }

    private static JsonObject Tool(string name, string description, JsonObject properties, params string[] required) => new()
    {
        ["type"] = "function",
        ["function"] = new JsonObject
        {
            ["name"] = name,
            ["description"] = description,
            ["parameters"] = new JsonObject { ["type"] = "object", ["properties"] = properties, ["required"] = new JsonArray(required.Select(x => (JsonNode)x).ToArray()) }
        }
    };

    private sealed class ChatCustomer(string storeRefCode, string? deviceId, long? accountId)
    {
        public string StoreRefCode { get; } = storeRefCode;
        public string? DeviceId { get; } = deviceId;
        public long? AccountId { get; } = accountId;
    }

    private sealed class ChatTurn(string role, string text)
    {
        public string Role { get; } = role;
        public string Text { get; } = text;
    }

    private sealed class UsageCounter
    {
        public int Count;
    }
}
