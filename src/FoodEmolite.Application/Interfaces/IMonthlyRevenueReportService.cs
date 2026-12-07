namespace FoodEmolite.Application.Interfaces;

public interface IMonthlyRevenueReportService
{
    Task<int> SendPendingReportsAsync(CancellationToken cancellationToken = default);
}
