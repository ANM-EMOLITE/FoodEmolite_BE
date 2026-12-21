using FoodEmolite.Application.DTOs.Chatbot;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface ICustomerChatbotService
{
    /// <summary>Đã cấu hình API key hay chưa — trang khách chỉ hiện nút chat khi bật.</summary>
    bool IsEnabled { get; }

    Task<BaseResponse<CustomerChatResponseDto>> SendAsync(CustomerChatRequestDto request, long? currentUserId, string clientIp, CancellationToken cancellationToken);
}
