using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using FoodEmolite.Application.DTOs.Revenue;
using FoodEmolite.Application.Helpers;

namespace FoodEmolite.Application.Tests.Helpers;

public class RevenueReportExcelTests
{
    private static AgentRevenueResponseDto SampleData() => new()
    {
        TotalOrders = 12,
        TotalCancelledOrders = 2,
        TotalRevenue = 1_250_000,
        TotalCost = 700_000,
        TotalProfit = 550_000,
        LineChart = Enumerable.Range(1, 30).Select(day => new RevenueLineChartDto
        {
            Label = $"{day:00}/11/2026",
            OrderCount = day == 1 ? 10 : 0,
            Revenue = day == 1 ? 1_250_000 : 0,
            Cost = day == 1 ? 700_000 : 0,
            Profit = day == 1 ? 550_000 : 0
        }).ToList(),
        PeakHours = Enumerable.Range(0, 24).Select(hour => new RevenueHourDto { Hour = hour, Orders = hour == 11 ? 10 : 0, Revenue = hour == 11 ? 1_250_000 : 0 }).ToList()
    };

    private static List<TopSellingProductDto> SampleProducts() => new()
    {
        new() { FoodName = "Trà sữa", QuantitySold = 20, Revenue = 800_000, Cost = 400_000, Profit = 400_000 },
        new() { FoodName = "Bánh mì", QuantitySold = 10, Revenue = 450_000, Cost = 300_000, Profit = 150_000 }
    };

    private static XLWorkbook Open(byte[] content) => new(new MemoryStream(content));

    [Fact]
    public void Builds_dashboard_and_data_sheets_in_order()
    {
        using var workbook = Open(RevenueReportExcel.Build("Quán A", "Tháng 11/2026", SampleData(), SampleProducts()));

        Assert.Equal(
            new[] { RevenueReportExcel.DashboardSheet, RevenueReportExcel.DailySheet, RevenueReportExcel.HourlySheet, RevenueReportExcel.ProductSheet },
            workbook.Worksheets.Select(x => x.Name));
    }

    [Fact]
    public void Generated_file_is_valid_open_xml()
    {
        var content = RevenueReportExcel.Build("Quán A", "Tháng 11/2026", SampleData(), SampleProducts());

        using var document = SpreadsheetDocument.Open(new MemoryStream(content), false);
        var errors = new OpenXmlValidator().Validate(document).Select(x => $"{x.Path?.XPath}: {x.Description}").ToList();

        Assert.Empty(errors);
    }

    [Fact]
    public void Dashboard_has_four_native_charts()
    {
        var content = RevenueReportExcel.Build("Quán A", "Tháng 11/2026", SampleData(), SampleProducts());

        using var document = SpreadsheetDocument.Open(new MemoryStream(content), false);
        var charts = document.WorkbookPart!.WorksheetParts.SelectMany(x => x.DrawingsPart?.ChartParts ?? Enumerable.Empty<ChartPart>()).ToList();

        Assert.Equal(4, charts.Count);
    }

    [Fact]
    public void Skips_product_and_doughnut_charts_when_there_is_no_data()
    {
        var empty = new AgentRevenueResponseDto
        {
            LineChart = Enumerable.Range(1, 30).Select(day => new RevenueLineChartDto { Label = $"{day:00}/11/2026" }).ToList()
        };
        var content = RevenueReportExcel.Build("Quán A", "Tháng 11/2026", empty, new List<TopSellingProductDto>());

        using var document = SpreadsheetDocument.Open(new MemoryStream(content), false);

        Assert.Equal(2, document.WorkbookPart!.WorksheetParts.SelectMany(x => x.DrawingsPart?.ChartParts ?? Enumerable.Empty<ChartPart>()).Count());
        Assert.Empty(new OpenXmlValidator().Validate(document));
    }

    [Fact]
    public void Dashboard_shows_kpis()
    {
        using var workbook = Open(RevenueReportExcel.Build("Quán A", "Tháng 11/2026", SampleData(), SampleProducts()));
        var sheet = workbook.Worksheet(RevenueReportExcel.DashboardSheet);

        Assert.Equal("BÁO CÁO DOANH THU", sheet.Cell(1, 1).GetString());
        Assert.Contains("Quán A", sheet.Cell(2, 1).GetString());
        Assert.Equal(1_250_000m, sheet.Cell(6, 1).GetValue<decimal>());
        Assert.Equal(550_000m, sheet.Cell(6, 3).GetValue<decimal>());
        Assert.Equal(0.44, sheet.Cell(6, 5).GetValue<double>(), 3);
        Assert.Equal(10, sheet.Cell(6, 7).GetValue<int>());
    }

    [Fact]
    public void Daily_sheet_has_real_dates_weekdays_and_total()
    {
        using var workbook = Open(RevenueReportExcel.Build("Quán A", "Tháng 11/2026", SampleData(), SampleProducts()));
        var sheet = workbook.Worksheet(RevenueReportExcel.DailySheet);

        Assert.Equal(new DateTime(2026, 11, 1), sheet.Cell(5, 1).GetDateTime());
        Assert.Equal("Chủ nhật", sheet.Cell(5, 2).GetString());
        Assert.Equal("Tổng cộng", sheet.Cell(35, 1).GetString());
        Assert.Equal(1_250_000m, sheet.Cell(35, 4).GetValue<decimal>());
    }

    [Fact]
    public void Hourly_sheet_lists_all_24_hours()
    {
        using var workbook = Open(RevenueReportExcel.Build("Quán A", "Tháng 11/2026", SampleData(), SampleProducts()));
        var sheet = workbook.Worksheet(RevenueReportExcel.HourlySheet);

        Assert.Equal("00h", sheet.Cell(5, 1).GetString());
        Assert.Equal("23h", sheet.Cell(28, 1).GetString());
        Assert.Equal(10, sheet.Cell(16, 3).GetValue<int>());
    }

    [Fact]
    public void Product_sheet_is_ranked_with_revenue_share()
    {
        using var workbook = Open(RevenueReportExcel.Build("Quán A", "Tháng 11/2026", SampleData(), SampleProducts()));
        var sheet = workbook.Worksheet(RevenueReportExcel.ProductSheet);

        Assert.Equal(1, sheet.Cell(5, 1).GetValue<int>());
        Assert.Equal("Trà sữa", sheet.Cell(5, 2).GetString());
        Assert.Equal(0.64, sheet.Cell(5, 5).GetValue<double>(), 3);
        Assert.Equal("Bánh mì", sheet.Cell(6, 2).GetString());
    }
}
