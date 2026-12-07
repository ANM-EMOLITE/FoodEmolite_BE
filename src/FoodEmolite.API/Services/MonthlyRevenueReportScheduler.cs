using FoodEmolite.Application.Interfaces;

namespace FoodEmolite.API.Services;

public class MonthlyRevenueReportScheduler : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<MonthlyRevenueReportScheduler> _logger;

    public MonthlyRevenueReportScheduler(IServiceScopeFactory serviceScopeFactory, ILogger<MonthlyRevenueReportScheduler> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var sent = await scope.ServiceProvider.GetRequiredService<IMonthlyRevenueReportService>().SendPendingReportsAsync(stoppingToken);

                if (sent > 0)
                    _logger.LogInformation("Đã gửi {Count} báo cáo doanh thu tháng", sent);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Quét gửi báo cáo doanh thu tháng thất bại");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
