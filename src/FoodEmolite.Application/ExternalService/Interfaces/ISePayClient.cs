using FoodEmolite.Application.DTOs.SePay;

namespace FoodEmolite.Application.ExternalService.Interfaces;

public interface ISePayClient
{
    /// <summary>Danh sách giao dịch của tài khoản SePay theo khoảng ngày, tối đa 5000 giao dịch gần nhất.</summary>
    Task<List<SePayTransactionDto>> GetTransactionsAsync(string apiToken, DateTime fromDate, DateTime toDate);
}
