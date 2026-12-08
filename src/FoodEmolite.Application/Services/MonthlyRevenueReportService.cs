using FoodEmolite.Application.DTOs.Email;
using FoodEmolite.Application.DTOs.Revenue;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Application.Templates;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodEmolite.Application.Services;

public class MonthlyRevenueReportService : IMonthlyRevenueReportService
{
    private const int SendHour = 8;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IRevenueService _revenueService;
    private readonly IEmailService _emailService;
    private readonly ILogger<MonthlyRevenueReportService> _logger;
    private readonly EmailSettingsDto _emailSettings;

    public MonthlyRevenueReportService(IUnitOfWork unitOfWork, IRevenueService revenueService, IEmailService emailService, ILogger<MonthlyRevenueReportService> logger, IOptions<EmailSettingsDto> emailSettings)
    {
        _emailSettings = emailSettings.Value;
        _unitOfWork = unitOfWork;
        _revenueService = revenueService;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<int> SendPendingReportsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeHelper.VnNow;
        var thisMonth = new DateTime(now.Year, now.Month, 1);

        if (now < thisMonth.AddHours(SendHour))
            return 0;

        var reportMonth = thisMonth.AddMonths(-1);
        var monthEnd = thisMonth.AddDays(-1);
        var reportRepo = _unitOfWork.GetRepository<MonthlyRevenueReport>();
        var handledStores = reportRepo.Query().Where(x => x.ReportMonth == reportMonth).Select(x => x.StoreRefCode);

        var stores = await _unitOfWork.GetRepository<Store>().Query()
            .AsNoTracking()
            .Where(x => !x.IsDeleted && x.OwnerAccountId != null && x.CreatedAt < thisMonth && !handledStores.Contains(x.RefCode!))
            .Join(_unitOfWork.GetRepository<Account>().Query(), store => store.OwnerAccountId, account => account.Id,
                (store, account) => new { store.RefCode, store.StoreName, OwnerAccountId = account.Id, account.Email })
            .ToListAsync(cancellationToken);

        var sent = 0;
        var monthLabel = reportMonth.ToString("MM/yyyy");
        var query = new RevenueQueryDto { FromDate = reportMonth, ToDate = monthEnd, GroupBy = "day" };
        var previousQuery = new RevenueQueryDto { FromDate = reportMonth.AddMonths(-1), ToDate = reportMonth.AddDays(-1), GroupBy = "day" };

        foreach (var store in stores)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                var revenue = await _revenueService.GetAgentRevenueAsync(store.OwnerAccountId, query);
                var hasEmail = !string.IsNullOrWhiteSpace(store.Email);

                if (revenue.IsSuccess && revenue.Data!.TotalOrders > 0 && hasEmail)
                {
                    var products = (await _revenueService.GetAgentTopSellingProductsAsync(store.OwnerAccountId, query, 1000)).Data ?? new List<TopSellingProductDto>();
                    var previous = await _revenueService.GetAgentRevenueAsync(store.OwnerAccountId, previousQuery);
                    var excel = RevenueReportExcel.Build(store.StoreName, $"Tháng {monthLabel} (01/{monthLabel} - {monthEnd:dd/MM/yyyy})", revenue.Data, products);

                    await _emailService.SendEmailAsync(new[] { store.Email! }, $"[FoodEmolite] Hiệu suất cửa hàng tháng {monthLabel} - {store.StoreName}",
                        MonthlyRevenueEmailTemplate.Build(store.StoreName, monthLabel, revenue.Data, previous.IsSuccess ? previous.Data : null, products, _emailSettings.FoodWebUrl),
                        new[] { new EmailAttachment { FileName = $"BaoCaoDoanhThu_{reportMonth:MM_yyyy}.xlsx", Content = excel } });
                    sent++;
                }

                await reportRepo.AddAsync(new MonthlyRevenueReport
                {
                    StoreRefCode = store.RefCode!,
                    ReportMonth = reportMonth,
                    SentToEmail = revenue.IsSuccess && revenue.Data!.TotalOrders > 0 && hasEmail ? store.Email : null,
                    CreatedAt = DateTimeHelper.VnNow
                });
                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gửi báo cáo doanh thu tháng {Month} cho cửa hàng {StoreRefCode} thất bại", monthLabel, store.RefCode);
            }
        }

        return sent;
    }
}
