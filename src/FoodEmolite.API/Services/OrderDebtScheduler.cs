using FoodEmolite.Application.Interfaces;

namespace FoodEmolite.API.Services;

/// <summary>Quét đơn quá 24h vẫn chưa thanh toán → ghi nợ "Khách phải trả".</summary>
public class OrderDebtScheduler : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _serviceScopeFactory;

    public OrderDebtScheduler(IServiceScopeFactory serviceScopeFactory)
    {
        _serviceScopeFactory = serviceScopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceScopeFactory.CreateScope();

                await scope.ServiceProvider
                    .GetRequiredService<IStoreFinanceService>()
                    .OpenOverdueCustomerDebtsAsync();
            }
            catch
            {
                // best-effort: lượt sau quét lại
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
