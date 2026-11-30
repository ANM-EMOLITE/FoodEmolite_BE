using FoodEmolite.Application.Interfaces;

namespace FoodEmolite.API.Services;

/// <summary>
/// Quét định kỳ link đặt món quá hạn → EXPIRED, ghi log System và bắn realtime để khách đang mở link bị khoá ngay.
/// </summary>
public class OrderLinkExpiryScheduler : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _serviceScopeFactory;

    public OrderLinkExpiryScheduler(IServiceScopeFactory serviceScopeFactory)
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
                    .GetRequiredService<IOrderLinkService>()
                    .ExpireDueLinksAsync();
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
