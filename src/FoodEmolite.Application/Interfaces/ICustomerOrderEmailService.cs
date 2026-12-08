using FoodEmolite.Application.DTOs.Email;

namespace FoodEmolite.Application.Interfaces;

public interface ICustomerOrderEmailService
{
    void QueueOrder(long orderId, CustomerOrderEmailKind kind);
    void QueueReview(long reviewId, int pointsEarned);
}
