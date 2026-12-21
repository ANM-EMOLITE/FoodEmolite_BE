using FoodEmolite.Application.DTOs.Profile;
using FoodEmolite.Application.DTOs.StoreFood;

namespace FoodEmolite.Application.DTOs.Chatbot;

public class CustomerChatRequestDto
{
    public string StoreRefCode { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    /// <summary>Mã cuộc trò chuyện do server trả về ở tin trước, để trống khi bắt đầu.</summary>
    public string? ConversationId { get; set; }

    /// <summary>Mã thiết bị của khách vãng lai, dùng để tra đơn của chính khách đó.</summary>
    public string? DeviceId { get; set; }

    /// <summary>Giỏ hàng khách đang thấy trên trang, để bot đọc đúng món và tổng tiền.</summary>
    public ChatCartDto? Cart { get; set; }
}

public class ChatCartDto
{
    public List<string> Items { get; set; } = new();

    public decimal TotalAmount { get; set; }

    public bool HasPayLaterItem { get; set; }
}

public class CustomerChatResponseDto
{
    public string ConversationId { get; set; } = string.Empty;

    /// <summary>Chữ cần nhấn mạnh nằm giữa hai cặp dấu **.</summary>
    public string Reply { get; set; } = string.Empty;

    /// <summary>Món trang khách cần thêm vào giỏ. Khách vẫn tự bấm đặt đơn.</summary>
    public List<ChatCartItemDto> CartItems { get; set; } = new();

    /// <summary>Đơn chưa thanh toán kèm mã QR để khách quét lại.</summary>
    public List<ChatPaymentDto> Payments { get; set; } = new();

    /// <summary>Nút mở nhanh trang: CHECKOUT | HISTORY | DELIVERY_INFO | WALLET | LOGIN.</summary>
    public List<string> Pages { get; set; } = new();
}

public class ChatCartItemDto
{
    public StoreFoodResponseDto Food { get; set; } = null!;

    public int Quantity { get; set; }

    public List<long> OptionIds { get; set; } = new();
}

public class ChatPaymentDto
{
    public string OrderCode { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public List<string> Items { get; set; } = new();

    public StorePaymentInfoResponseDto PaymentInfo { get; set; } = null!;
}
