using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using FoodEmolite.Application.DTOs.Revenue;
using FoodEmolite.Shared.Common;
using System.Globalization;
using A = DocumentFormat.OpenXml.Drawing;
using C = DocumentFormat.OpenXml.Drawing.Charts;
using S = DocumentFormat.OpenXml.Spreadsheet;
using Xdr = DocumentFormat.OpenXml.Drawing.Spreadsheet;

namespace FoodEmolite.Application.Helpers;

public static class RevenueReportExcel
{
    public const string DashboardSheet = "Tổng quan";
    public const string DailySheet = "Theo ngày";
    public const string HourlySheet = "Theo giờ";
    public const string ProductSheet = "Món bán chạy";

    private const string MoneyFormat = "#,##0\" đ\"";
    private const string CountFormat = "#,##0";
    private const string PercentFormat = "0.0%";
    private const int DataStartRow = 5;

    private const string Primary = "6D28D9";
    private const string PrimaryDark = "4C1D95";
    private const string Violet = "8B5CF6";
    private const string Lavender = "A78BFA";
    private const string Amber = "F59E0B";
    private const string Muted = "6B7280";
    private const string Soft = "F5F3FF";
    private const string Zebra = "FAF9FF";
    private const string Line = "E4DEFA";

    private static readonly string[] DoughnutColors = ["6D28D9", "8B5CF6", "A78BFA", "F59E0B", "C4B5FD"];

    private static readonly (string Name, string Range, int[] Hours)[] DayParts =
    [
        ("Sáng", "05:00 - 10:59", [5, 6, 7, 8, 9, 10]),
        ("Trưa", "11:00 - 13:59", [11, 12, 13]),
        ("Chiều", "14:00 - 17:59", [14, 15, 16, 17]),
        ("Tối", "18:00 - 21:59", [18, 19, 20, 21]),
        ("Khuya", "22:00 - 04:59", [22, 23, 0, 1, 2, 3, 4])
    ];

    private static XLColor Hex(string value) => XLColor.FromHtml("#" + value);

    private static string Weekday(DateTime date) => date.DayOfWeek == DayOfWeek.Sunday ? "Chủ nhật" : $"Thứ {(int)date.DayOfWeek + 1}";

    public static byte[] Build(string storeName, string period, AgentRevenueResponseDto data, List<TopSellingProductDto> products)
    {
        var days = data.LineChart
            .Select(x => (Item: x, Date: DateTime.TryParseExact(x.Label, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : (DateTime?)null))
            .ToList();
        var hours = Enumerable.Range(0, 24)
            .Select(hour => data.PeakHours.FirstOrDefault(x => x.Hour == hour) ?? new RevenueHourDto { Hour = hour })
            .ToList();
        var paidOrders = days.Sum(x => x.Item.OrderCount);

        using var workbook = new XLWorkbook();
        workbook.Style.Font.FontName = "Calibri";
        workbook.Style.Font.FontSize = 11;

        var dashboard = workbook.Worksheets.Add(DashboardSheet);
        var daily = workbook.Worksheets.Add(DailySheet);
        var hourly = workbook.Worksheets.Add(HourlySheet);
        var food = workbook.Worksheets.Add(ProductSheet);

        void SetupDataSheet(IXLWorksheet sheet, string title, (string Header, double Width, string? Format)[] columns)
        {
            sheet.TabColor = Hex(Lavender);
            sheet.ShowGridLines = false;

            var banner = sheet.Range(1, 1, 1, columns.Length).Merge();
            banner.Value = title.ToUpper();
            banner.Style.Font.SetBold().Font.SetFontSize(15).Font.SetFontColor(XLColor.White)
                .Fill.SetBackgroundColor(Hex(Primary))
                .Alignment.SetVertical(XLAlignmentVerticalValues.Center).Alignment.SetIndent(1);
            sheet.Row(1).Height = 30;

            var subtitle = sheet.Range(2, 1, 2, columns.Length).Merge();
            subtitle.Value = $"{storeName}  •  {period}";
            subtitle.Style.Font.SetItalic().Font.SetFontColor(Hex(Muted)).Alignment.SetIndent(1);

            for (var i = 0; i < columns.Length; i++)
            {
                sheet.Column(i + 1).Width = columns[i].Width;
                if (columns[i].Format != null)
                    sheet.Column(i + 1).Style.NumberFormat.Format = columns[i].Format;

                var header = sheet.Cell(DataStartRow - 1, i + 1);
                header.Value = columns[i].Header;
                header.Style.Font.SetBold().Font.SetFontColor(XLColor.White)
                    .Fill.SetBackgroundColor(Hex(PrimaryDark))
                    .Alignment.SetHorizontal(i == 0 ? XLAlignmentHorizontalValues.Left : XLAlignmentHorizontalValues.Center)
                    .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
                    .Alignment.SetWrapText();
            }

            sheet.Row(DataStartRow - 1).Height = 22;
            sheet.SheetView.FreezeRows(DataStartRow - 1);
            sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            sheet.PageSetup.FitToPages(1, 0);
            sheet.PageSetup.SetRowsToRepeatAtTop(DataStartRow - 1, DataStartRow - 1);
        }

        void StyleBody(IXLWorksheet sheet, int rowCount, int columnCount)
        {
            if (rowCount == 0)
                return;

            var body = sheet.Range(DataStartRow, 1, DataStartRow + rowCount - 1, columnCount);
            body.Style.Border.SetInsideBorder(XLBorderStyleValues.Hair).Border.SetInsideBorderColor(Hex(Line))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(Hex(Line))
                .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

            for (var row = 0; row < rowCount; row += 2)
                sheet.Range(DataStartRow + row, 1, DataStartRow + row, columnCount).Style.Fill.SetBackgroundColor(Hex(Zebra));
        }

        void StyleTotal(IXLWorksheet sheet, int row, int columnCount)
        {
            var total = sheet.Range(row, 1, row, columnCount);
            total.Style.Font.SetBold().Font.SetFontColor(Hex(PrimaryDark))
                .Fill.SetBackgroundColor(Hex("EDE9FE"))
                .Border.SetTopBorder(XLBorderStyleValues.Medium).Border.SetTopBorderColor(Hex(Primary));
            sheet.Row(row).Height = 20;
        }

        void AddDataBar(IXLWorksheet sheet, int column, int rowCount, string color)
        {
            if (rowCount > 0)
                sheet.Range(DataStartRow, column, DataStartRow + rowCount - 1, column)
                    .AddConditionalFormat().DataBar(Hex(color)).LowestValue().HighestValue();
        }

        SetupDataSheet(daily, "Doanh thu theo ngày",
        [
            ("Ngày", 14, "dd/MM/yyyy"), ("Thứ", 11, null), ("Số đơn", 10, CountFormat),
            ("Doanh thu", 17, MoneyFormat), ("Giá vốn", 17, MoneyFormat), ("Lợi nhuận", 17, MoneyFormat), ("Biên lợi nhuận", 13, PercentFormat)
        ]);

        for (var i = 0; i < days.Count; i++)
        {
            var (item, date) = days[i];
            var row = DataStartRow + i;
            daily.Cell(row, 1).Value = date.HasValue ? date.Value : item.Label;
            daily.Cell(row, 2).Value = date.HasValue ? Weekday(date.Value) : "";
            daily.Cell(row, 3).Value = item.OrderCount;
            daily.Cell(row, 4).Value = item.Revenue;
            daily.Cell(row, 5).Value = item.Cost;
            daily.Cell(row, 6).Value = item.Profit;
            daily.Cell(row, 7).Value = item.Revenue > 0 ? (double)(item.Profit / item.Revenue) : 0;

            if (date?.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                daily.Cell(row, 2).Style.Font.SetFontColor(Hex(Primary));
        }

        StyleBody(daily, days.Count, 7);
        daily.Range(DataStartRow, 2, DataStartRow + Math.Max(days.Count, 1) - 1, 3).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        AddDataBar(daily, 4, days.Count, Lavender);

        var dailyTotalRow = DataStartRow + days.Count;
        daily.Cell(dailyTotalRow, 1).Value = "Tổng cộng";
        daily.Cell(dailyTotalRow, 3).Value = paidOrders;
        daily.Cell(dailyTotalRow, 4).Value = data.TotalRevenue;
        daily.Cell(dailyTotalRow, 5).Value = data.TotalCost;
        daily.Cell(dailyTotalRow, 6).Value = data.TotalProfit;
        daily.Cell(dailyTotalRow, 7).Value = data.TotalRevenue > 0 ? (double)(data.TotalProfit / data.TotalRevenue) : 0;
        StyleTotal(daily, dailyTotalRow, 7);

        SetupDataSheet(hourly, "Đơn hàng theo giờ",
        [
            ("Giờ", 8, null), ("Khung giờ", 16, null), ("Số đơn", 10, CountFormat), ("Doanh thu", 17, MoneyFormat), ("Tỷ trọng đơn", 13, PercentFormat)
        ]);

        var hourOrders = hours.Sum(x => x.Orders);
        for (var i = 0; i < hours.Count; i++)
        {
            var row = DataStartRow + i;
            hourly.Cell(row, 1).Value = $"{hours[i].Hour:00}h";
            hourly.Cell(row, 2).Value = $"{hours[i].Hour:00}:00 - {hours[i].Hour:00}:59";
            hourly.Cell(row, 3).Value = hours[i].Orders;
            hourly.Cell(row, 4).Value = hours[i].Revenue;
            hourly.Cell(row, 5).Value = hourOrders > 0 ? (double)hours[i].Orders / hourOrders : 0;
        }

        StyleBody(hourly, hours.Count, 5);
        hourly.Range(DataStartRow, 1, DataStartRow + hours.Count - 1, 3).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        AddDataBar(hourly, 3, hours.Count, Violet);

        var hourlyTotalRow = DataStartRow + hours.Count;
        hourly.Cell(hourlyTotalRow, 1).Value = "Tổng cộng";
        hourly.Cell(hourlyTotalRow, 3).Value = hourOrders;
        hourly.Cell(hourlyTotalRow, 4).Value = hours.Sum(x => x.Revenue);
        hourly.Cell(hourlyTotalRow, 5).Value = hourOrders > 0 ? 1 : 0;
        StyleTotal(hourly, hourlyTotalRow, 5);

        SetupDataSheet(food, "Món bán chạy",
        [
            ("Hạng", 7, null), ("Tên món", 32, null), ("SL bán", 10, CountFormat), ("Doanh thu", 17, MoneyFormat),
            ("Tỷ trọng DT", 12, PercentFormat), ("Giá vốn", 17, MoneyFormat), ("Lợi nhuận", 17, MoneyFormat), ("Biên lợi nhuận", 13, PercentFormat)
        ]);

        var productRevenue = products.Sum(x => x.Revenue);
        for (var i = 0; i < products.Count; i++)
        {
            var product = products[i];
            var row = DataStartRow + i;
            food.Cell(row, 1).Value = i + 1;
            food.Cell(row, 2).Value = product.FoodName;
            food.Cell(row, 3).Value = product.QuantitySold;
            food.Cell(row, 4).Value = product.Revenue;
            food.Cell(row, 5).Value = productRevenue > 0 ? (double)(product.Revenue / productRevenue) : 0;
            food.Cell(row, 6).Value = product.Cost;
            food.Cell(row, 7).Value = product.Profit;
            food.Cell(row, 8).Value = product.Revenue > 0 ? (double)(product.Profit / product.Revenue) : 0;
        }

        StyleBody(food, products.Count, 8);
        food.Range(DataStartRow, 1, DataStartRow + Math.Max(products.Count, 1) - 1, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        string[] medals = ["FDE68A", "E5E7EB", "FED7AA"];
        for (var i = 0; i < Math.Min(3, products.Count); i++)
            food.Cell(DataStartRow + i, 1).Style.Font.SetBold().Fill.SetBackgroundColor(Hex(medals[i]));
        AddDataBar(food, 4, products.Count, Lavender);

        var foodTotalRow = DataStartRow + products.Count;
        if (products.Count == 0)
        {
            food.Range(DataStartRow, 1, DataStartRow, 8).Merge().Value = "Chưa có món nào được bán trong kỳ";
            food.Cell(DataStartRow, 1).Style.Font.SetItalic().Font.SetFontColor(Hex(Muted)).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            foodTotalRow++;
        }

        food.Cell(foodTotalRow, 1).Value = "Tổng cộng";
        food.Cell(foodTotalRow, 3).Value = products.Sum(x => x.QuantitySold);
        food.Cell(foodTotalRow, 4).Value = productRevenue;
        food.Cell(foodTotalRow, 5).Value = productRevenue > 0 ? 1 : 0;
        food.Cell(foodTotalRow, 6).Value = products.Sum(x => x.Cost);
        food.Cell(foodTotalRow, 7).Value = products.Sum(x => x.Profit);
        food.Cell(foodTotalRow, 8).Value = productRevenue > 0 ? (double)(products.Sum(x => x.Profit) / productRevenue) : 0;
        StyleTotal(food, foodTotalRow, 8);

        dashboard.TabColor = Hex(Primary);
        dashboard.ShowGridLines = false;
        dashboard.SetTabActive();
        for (var column = 1; column <= 12; column++)
            dashboard.Column(column).Width = 12.5;

        var title = dashboard.Range("A1:L1").Merge();
        title.Value = "BÁO CÁO DOANH THU";
        title.Style.Font.SetBold().Font.SetFontSize(20).Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(Hex(Primary)).Alignment.SetVertical(XLAlignmentVerticalValues.Bottom).Alignment.SetIndent(1);
        dashboard.Row(1).Height = 38;

        var subtitle = dashboard.Range("A2:L2").Merge();
        subtitle.Value = $"{storeName}  •  {period}";
        subtitle.Style.Font.SetFontSize(12).Font.SetFontColor(Hex("EDE9FE"))
            .Fill.SetBackgroundColor(Hex(Primary)).Alignment.SetVertical(XLAlignmentVerticalValues.Top).Alignment.SetIndent(1);
        dashboard.Row(2).Height = 24;

        var generated = dashboard.Range("A3:L3").Merge();
        generated.Value = $"Xuất lúc {DateTimeHelper.VnNow:HH:mm dd/MM/yyyy} • FoodEmolite";
        generated.Style.Font.SetFontSize(9).Font.SetFontColor(Hex(Muted)).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

        var margin = data.TotalRevenue > 0 ? (double)(data.TotalProfit / data.TotalRevenue) : 0;
        var cancelRate = data.TotalOrders > 0 ? (double)data.TotalCancelledOrders / data.TotalOrders : 0;
        (string Label, object Value, string Format, string Note, bool Negative)[] kpis =
        [
            ("DOANH THU", data.TotalRevenue, MoneyFormat, "Đơn đã thanh toán", false),
            ("LỢI NHUẬN", data.TotalProfit, MoneyFormat, $"Giá vốn {data.TotalCost.ToString("#,##0", CultureInfo.GetCultureInfo("vi-VN"))} đ", data.TotalProfit < 0),
            ("BIÊN LỢI NHUẬN", margin, PercentFormat, "Lợi nhuận / doanh thu", margin < 0),
            ("ĐƠN THANH TOÁN", paidOrders, CountFormat, $"Trên tổng {data.TotalOrders} đơn", false),
            ("GIÁ TRỊ TB / ĐƠN", paidOrders > 0 ? data.TotalRevenue / paidOrders : 0, MoneyFormat, "Doanh thu / đơn", false),
            ("ĐƠN HUỶ / HOÀN", data.TotalCancelledOrders, CountFormat, $"{cancelRate:0.0%} tổng số đơn", false)
        ];

        for (var i = 0; i < kpis.Length; i++)
        {
            var column = 1 + i * 2;
            var card = dashboard.Range(5, column, 8, column + 1);
            card.Style.Fill.SetBackgroundColor(Hex(Soft))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(Hex("DDD6FE"))
                .Border.SetLeftBorder(XLBorderStyleValues.Thick).Border.SetLeftBorderColor(Hex(i % 2 == 0 ? Primary : Lavender));

            var label = dashboard.Range(5, column, 5, column + 1).Merge();
            label.Value = kpis[i].Label;
            label.Style.Font.SetBold().Font.SetFontSize(9).Font.SetFontColor(Hex(Muted)).Alignment.SetIndent(1)
                .Alignment.SetVertical(XLAlignmentVerticalValues.Bottom);

            var value = dashboard.Range(6, column, 7, column + 1).Merge();
            value.Value = XLCellValue.FromObject(kpis[i].Value);
            value.Style.NumberFormat.Format = kpis[i].Format;
            value.Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(Hex(kpis[i].Negative ? "DC2626" : PrimaryDark))
                .Alignment.SetIndent(1).Alignment.SetVertical(XLAlignmentVerticalValues.Center).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);

            var note = dashboard.Range(8, column, 8, column + 1).Merge();
            note.Value = kpis[i].Note;
            note.Style.Font.SetFontSize(9).Font.SetFontColor(Hex(Muted)).Alignment.SetIndent(1)
                .Alignment.SetVertical(XLAlignmentVerticalValues.Top);
        }

        dashboard.Row(5).Height = 20;
        dashboard.Row(6).Height = 16;
        dashboard.Row(7).Height = 16;
        dashboard.Row(8).Height = 20;

        void SectionTitle(string range, string text)
        {
            var section = dashboard.Range(range).Merge();
            section.Value = text;
            section.Style.Font.SetBold().Font.SetFontSize(11).Font.SetFontColor(Hex(PrimaryDark))
                .Border.SetBottomBorder(XLBorderStyleValues.Medium).Border.SetBottomBorderColor(Hex(Primary));
        }

        SectionTitle("G49:L49", "DOANH THU THEO BUỔI");
        string[] partHeaders = ["Buổi", "Khung giờ", "Số đơn", "Doanh thu", "", "Tỷ trọng"];
        for (var i = 0; i < partHeaders.Length; i++)
            dashboard.Cell(50, 7 + i).Value = partHeaders[i];
        dashboard.Range("J50:K50").Merge();
        dashboard.Range("G50:L50").Style.Font.SetBold().Font.SetFontSize(9).Font.SetFontColor(Hex(Muted))
            .Fill.SetBackgroundColor(Hex(Soft)).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        var partRevenueTotal = hours.Sum(x => x.Revenue);
        var partValues = new double[DayParts.Length];
        for (var i = 0; i < DayParts.Length; i++)
        {
            var row = 51 + i;
            var partHours = hours.Where(x => DayParts[i].Hours.Contains(x.Hour)).ToList();
            var revenue = partHours.Sum(x => x.Revenue);
            partValues[i] = (double)revenue;

            dashboard.Cell(row, 7).Value = DayParts[i].Name;
            dashboard.Cell(row, 8).Value = DayParts[i].Range;
            dashboard.Cell(row, 9).Value = partHours.Sum(x => x.Orders);
            dashboard.Range(row, 10, row, 11).Merge().Value = revenue;
            dashboard.Cell(row, 12).Value = partRevenueTotal > 0 ? (double)(revenue / partRevenueTotal) : 0;
            dashboard.Cell(row, 7).Style.Font.SetBold().Font.SetFontColor(Hex(DoughnutColors[i]));
        }

        var parts = dashboard.Range("G51:L55");
        parts.Style.Border.SetBottomBorder(XLBorderStyleValues.Hair).Border.SetBottomBorderColor(Hex(Line))
            .Border.SetInsideBorder(XLBorderStyleValues.Hair).Border.SetInsideBorderColor(Hex(Line))
            .Font.SetFontSize(10).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        dashboard.Range("H51:H55").Style.Font.SetFontSize(9).Font.SetFontColor(Hex(Muted));
        dashboard.Range("I51:I55").Style.NumberFormat.Format = CountFormat;
        dashboard.Range("J51:K55").Style.NumberFormat.Format = MoneyFormat;
        dashboard.Range("L51:L55").Style.NumberFormat.Format = PercentFormat;

        SectionTitle("G58:L58", "ĐIỂM NỔI BẬT");
        var vi = CultureInfo.GetCultureInfo("vi-VN");
        var bestDay = days.Where(x => x.Item.Revenue > 0).OrderByDescending(x => x.Item.Revenue).FirstOrDefault();
        var busiestHour = hours.Where(x => x.Orders > 0).OrderByDescending(x => x.Orders).FirstOrDefault();
        var bestProduct = products.FirstOrDefault();
        (string Label, string Value)[] highlights =
        [
            ("Ngày doanh thu cao nhất", bestDay.Item is null ? "—" : $"{(bestDay.Date.HasValue ? $"{bestDay.Date:dd/MM} ({Weekday(bestDay.Date.Value)})" : bestDay.Item.Label)} • {bestDay.Item.Revenue.ToString("#,##0", vi)} đ"),
            ("Khung giờ đông nhất", busiestHour is null ? "—" : $"{busiestHour.Hour:00}:00 - {busiestHour.Hour:00}:59 • {busiestHour.Orders} đơn"),
            ("Món bán chạy nhất", bestProduct is null ? "—" : $"{bestProduct.FoodName} • {bestProduct.QuantitySold} phần"),
            ("Số ngày có đơn", $"{days.Count(x => x.Item.OrderCount > 0)}/{days.Count} ngày")
        ];

        for (var i = 0; i < highlights.Length; i++)
        {
            var row = 59 + i;
            var label = dashboard.Range(row, 7, row, 8).Merge();
            label.Value = highlights[i].Label;
            label.Style.Font.SetFontSize(10).Font.SetFontColor(Hex(Muted));

            var value = dashboard.Range(row, 9, row, 12).Merge();
            value.Value = highlights[i].Value;
            value.Style.Font.SetBold().Font.SetFontSize(10).Font.SetFontColor(Hex(PrimaryDark));

            dashboard.Range(row, 7, row, 12).Style.Border.SetBottomBorder(XLBorderStyleValues.Hair).Border.SetBottomBorderColor(Hex(Line));
            dashboard.Row(row).Height = 20;
        }

        dashboard.PageSetup.PageOrientation = XLPageOrientation.Portrait;
        dashboard.PageSetup.FitToPages(1, 0);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var dayRange = (From: DataStartRow, To: DataStartRow + days.Count - 1);
        var top = Math.Min(5, products.Count);
        var charts = new List<ChartSpec>
        {
            new()
            {
                Title = "Doanh thu & lợi nhuận theo ngày",
                From = (0, 9), To = (12, 27),
                Categories = new ChartCategories($"'{DailySheet}'!$A${dayRange.From}:$A${dayRange.To}",
                    days.Select(x => x.Date.HasValue ? x.Date.Value.ToString("dd/MM") : x.Item.Label).ToArray())
                {
                    Numbers = days.All(x => x.Date.HasValue) ? days.Select(x => x.Date!.Value.ToOADate()).ToArray() : null,
                    Format = days.All(x => x.Date.HasValue) ? "dd/MM" : "General"
                },
                Series =
                {
                    new ChartSeries("Doanh thu", $"'{DailySheet}'!$D${dayRange.From}:$D${dayRange.To}", days.Select(x => (double)x.Item.Revenue).ToArray(), Violet, false),
                    new ChartSeries("Lợi nhuận", $"'{DailySheet}'!$F${dayRange.From}:$F${dayRange.To}", days.Select(x => (double)x.Item.Profit).ToArray(), Amber, true)
                },
                ValueFormat = "#,##0,\"K\"",
                ShowLegend = true
            },
            new()
            {
                Title = "Số đơn theo khung giờ",
                From = (6, 29), To = (12, 47),
                Categories = new ChartCategories($"'{HourlySheet}'!$A${DataStartRow}:$A${DataStartRow + 23}", hours.Select(x => $"{x.Hour:00}h").ToArray()),
                Series = { new ChartSeries("Số đơn", $"'{HourlySheet}'!$C${DataStartRow}:$C${DataStartRow + 23}", hours.Select(x => (double)x.Orders).ToArray(), Primary, false) },
                ValueFormat = CountFormat,
                GapWidth = 40
            }
        };

        if (top > 0)
            charts.Add(new ChartSpec
            {
                Title = $"Top {top} món bán chạy (số phần)",
                From = (0, 29), To = (6, 47),
                Categories = new ChartCategories($"'{ProductSheet}'!$B${DataStartRow}:$B${DataStartRow + top - 1}", products.Take(top).Select(x => x.FoodName).ToArray()),
                Series = { new ChartSeries("Số phần", $"'{ProductSheet}'!$C${DataStartRow}:$C${DataStartRow + top - 1}", products.Take(top).Select(x => (double)x.QuantitySold).ToArray(), Violet, false) },
                ValueFormat = CountFormat,
                Horizontal = true,
                ShowDataLabels = true,
                GapWidth = 60
            });

        if (partRevenueTotal > 0)
            charts.Add(new ChartSpec
            {
                Title = "Tỷ trọng doanh thu theo buổi",
                From = (0, 48), To = (6, 66),
                Categories = new ChartCategories($"'{DashboardSheet}'!$G$51:$G$55", DayParts.Select(x => x.Name).ToArray()),
                Series = { new ChartSeries("Doanh thu", $"'{DashboardSheet}'!$J$51:$J$55", partValues, Primary, false) },
                Doughnut = true,
                ShowLegend = true
            });

        return AddCharts(stream.ToArray(), DashboardSheet, charts);
    }

    private sealed class ChartCategories
    {
        public ChartCategories(string formula, string[] labels)
        {
            Formula = formula;
            Labels = labels;
        }

        public string Formula { get; }
        public string[] Labels { get; }
        public double[]? Numbers { get; set; }
        public string Format { get; set; } = "General";
    }

    private sealed class ChartSeries
    {
        public ChartSeries(string name, string formula, double[] values, string color, bool isLine)
        {
            Name = name;
            Formula = formula;
            Values = values;
            Color = color;
            IsLine = isLine;
        }

        public string Name { get; }
        public string Formula { get; }
        public double[] Values { get; }
        public string Color { get; }
        public bool IsLine { get; }
    }

    private sealed class ChartSpec
    {
        public string Title { get; set; } = string.Empty;
        public (int Column, int Row) From { get; set; }
        public (int Column, int Row) To { get; set; }
        public ChartCategories Categories { get; set; } = new("", Array.Empty<string>());
        public List<ChartSeries> Series { get; } = new();
        public string ValueFormat { get; set; } = "General";
        public bool Horizontal { get; set; }
        public bool Doughnut { get; set; }
        public bool ShowLegend { get; set; }
        public bool ShowDataLabels { get; set; }
        public int GapWidth { get; set; } = 60;
    }

    private static A.SolidFill Fill(string color) => new(new A.RgbColorModelHex { Val = color });

    private static C.TextProperties Text(int size, string color, bool bold = false) => new(
        new A.BodyProperties(),
        new A.ListStyle(),
        new A.Paragraph(
            new A.ParagraphProperties(new A.DefaultRunProperties(Fill(color)) { FontSize = size, Bold = bold }),
            new A.EndParagraphRunProperties { Language = "vi-VN" }));

    private static byte[] AddCharts(byte[] content, string sheetName, List<ChartSpec> charts)
    {
        using var stream = new MemoryStream();
        stream.Write(content);

        using (var document = SpreadsheetDocument.Open(stream, true))
        {
            var workbookPart = document.WorkbookPart!;
            var sheet = workbookPart.Workbook.Sheets!.Elements<S.Sheet>().First(x => x.Name == sheetName);
            var worksheetPart = (WorksheetPart)workbookPart.GetPartById(sheet.Id!);
            var drawingsPart = worksheetPart.DrawingsPart ?? worksheetPart.AddNewPart<DrawingsPart>();
            drawingsPart.WorksheetDrawing ??= new Xdr.WorksheetDrawing();

            if (worksheetPart.Worksheet.GetFirstChild<S.Drawing>() is null)
            {
                var drawing = new S.Drawing { Id = worksheetPart.GetIdOfPart(drawingsPart) };
                var before = worksheetPart.Worksheet.ChildElements.FirstOrDefault(x =>
                    x is S.LegacyDrawing or S.LegacyDrawingHeaderFooter or S.Picture or S.OleObjects or S.Controls or S.WebPublishItems or S.TableParts or S.WorksheetExtensionList);

                if (before is null)
                    worksheetPart.Worksheet.Append(drawing);
                else
                    worksheetPart.Worksheet.InsertBefore(drawing, before);
            }

            uint shapeId = 1;
            foreach (var spec in charts)
            {
                var chartPart = drawingsPart.AddNewPart<ChartPart>();
                chartPart.ChartSpace = BuildChartSpace(spec);

                drawingsPart.WorksheetDrawing.Append(new Xdr.TwoCellAnchor(
                    new Xdr.FromMarker(new Xdr.ColumnId(spec.From.Column.ToString()), new Xdr.ColumnOffset("0"), new Xdr.RowId(spec.From.Row.ToString()), new Xdr.RowOffset("0")),
                    new Xdr.ToMarker(new Xdr.ColumnId(spec.To.Column.ToString()), new Xdr.ColumnOffset("0"), new Xdr.RowId(spec.To.Row.ToString()), new Xdr.RowOffset("0")),
                    new Xdr.GraphicFrame(
                        new Xdr.NonVisualGraphicFrameProperties(
                            new Xdr.NonVisualDrawingProperties { Id = shapeId, Name = $"Chart {shapeId}" },
                            new Xdr.NonVisualGraphicFrameDrawingProperties()),
                        new Xdr.Transform(new A.Offset { X = 0, Y = 0 }, new A.Extents { Cx = 0, Cy = 0 }),
                        new A.Graphic(new A.GraphicData(new C.ChartReference { Id = drawingsPart.GetIdOfPart(chartPart) })
                        {
                            Uri = "http://schemas.openxmlformats.org/drawingml/2006/chart"
                        }))
                    { Macro = "" },
                    new Xdr.ClientData()));
                shapeId++;
            }

            drawingsPart.WorksheetDrawing.Save();
            worksheetPart.Worksheet.Save();
        }

        return stream.ToArray();
    }

    private static C.ChartSpace BuildChartSpace(ChartSpec spec)
    {
        const uint categoryAxisId = 500001;
        const uint valueAxisId = 500002;

        C.CategoryAxisData Categories() => spec.Categories.Numbers is { } numbers
            ? new(new C.NumberReference(
                new C.Formula(spec.Categories.Formula),
                new C.NumberingCache(
                    new[] { new C.FormatCode(spec.Categories.Format), (OpenXmlElement)new C.PointCount { Val = (uint)numbers.Length } }
                        .Concat(numbers.Select((value, index) => new C.NumericPoint(new C.NumericValue(value.ToString(CultureInfo.InvariantCulture))) { Index = (uint)index })))))
            : new(new C.StringReference(
            new C.Formula(spec.Categories.Formula),
            new C.StringCache(
                new[] { new C.PointCount { Val = (uint)spec.Categories.Labels.Length } }.Cast<OpenXmlElement>()
                    .Concat(spec.Categories.Labels.Select((label, index) => new C.StringPoint(new C.NumericValue(label)) { Index = (uint)index })))));

        C.Values Values(ChartSeries series) => new(new C.NumberReference(
            new C.Formula(series.Formula),
            new C.NumberingCache(
                new[] { new C.FormatCode("General"), (OpenXmlElement)new C.PointCount { Val = (uint)series.Values.Length } }
                    .Concat(series.Values.Select((value, index) => new C.NumericPoint(new C.NumericValue(value.ToString(CultureInfo.InvariantCulture))) { Index = (uint)index })))));

        C.DataLabels DataLabels(bool percent) => new(
            new C.NumberingFormat { FormatCode = percent ? "0%" : "#,##0", SourceLinked = false },
            Text(900, percent ? "FFFFFF" : "4B5563", true),
            new C.ShowLegendKey { Val = false },
            new C.ShowValue { Val = !percent },
            new C.ShowCategoryName { Val = false },
            new C.ShowSeriesName { Val = false },
            new C.ShowPercent { Val = percent },
            new C.ShowBubbleSize { Val = false });

        var plotArea = new C.PlotArea(new C.Layout());

        if (spec.Doughnut)
        {
            var series = spec.Series[0];
            var doughnutSeries = new C.PieChartSeries(new C.Index { Val = 0 }, new C.Order { Val = 0 }, new C.SeriesText(new C.NumericValue(series.Name)));

            for (var i = 0; i < series.Values.Length; i++)
                doughnutSeries.Append(new C.DataPoint(
                    new C.Index { Val = (uint)i },
                    new C.Bubble3D { Val = false },
                    new C.ChartShapeProperties(Fill(DoughnutColors[i % DoughnutColors.Length]), new A.Outline(Fill("FFFFFF")) { Width = 19050 })));

            doughnutSeries.Append(DataLabels(true), Categories(), Values(series));
            plotArea.Append(new C.DoughnutChart(new C.VaryColors { Val = true }, doughnutSeries, new C.FirstSliceAngle { Val = 0 }, new C.HoleSize { Val = 58 }));
        }
        else
        {
            var barChart = new C.BarChart(
                new C.BarDirection { Val = spec.Horizontal ? C.BarDirectionValues.Bar : C.BarDirectionValues.Column },
                new C.BarGrouping { Val = C.BarGroupingValues.Clustered },
                new C.VaryColors { Val = false });
            var lineChart = new C.LineChart(new C.Grouping { Val = C.GroupingValues.Standard }, new C.VaryColors { Val = false });

            for (var i = 0; i < spec.Series.Count; i++)
            {
                var series = spec.Series[i];
                if (series.IsLine)
                {
                    lineChart.Append(new C.LineChartSeries(
                        new C.Index { Val = (uint)i },
                        new C.Order { Val = (uint)i },
                        new C.SeriesText(new C.NumericValue(series.Name)),
                        new C.ChartShapeProperties(new A.Outline(Fill(series.Color), new A.Round()) { Width = 28575, CapType = A.LineCapValues.Round }),
                        new C.Marker(
                            new C.Symbol { Val = C.MarkerStyleValues.Circle },
                            new C.Size { Val = 5 },
                            new C.ChartShapeProperties(Fill("FFFFFF"), new A.Outline(Fill(series.Color)) { Width = 15875 })),
                        Categories(),
                        Values(series),
                        new C.Smooth { Val = false }));
                }
                else
                {
                    var barSeries = new C.BarChartSeries(
                        new C.Index { Val = (uint)i },
                        new C.Order { Val = (uint)i },
                        new C.SeriesText(new C.NumericValue(series.Name)),
                        new C.ChartShapeProperties(Fill(series.Color), new A.Outline(new A.NoFill())),
                        new C.InvertIfNegative { Val = false });

                    if (spec.ShowDataLabels)
                    {
                        var labels = DataLabels(false);
                        labels.InsertAfter(new C.DataLabelPosition { Val = C.DataLabelPositionValues.OutsideEnd }, labels.GetFirstChild<C.TextProperties>());
                        barSeries.Append(labels);
                    }

                    barSeries.Append(Categories(), Values(series));
                    barChart.Append(barSeries);
                }
            }

            barChart.Append(new C.GapWidth { Val = (ushort)spec.GapWidth }, new C.AxisId { Val = categoryAxisId }, new C.AxisId { Val = valueAxisId });
            plotArea.Append(barChart);

            if (lineChart.Elements<C.LineChartSeries>().Any())
            {
                lineChart.Append(new C.ShowMarker { Val = true }, new C.AxisId { Val = categoryAxisId }, new C.AxisId { Val = valueAxisId });
                plotArea.Append(lineChart);
            }

            plotArea.Append(
                new C.CategoryAxis(
                    new C.AxisId { Val = categoryAxisId },
                    new C.Scaling(new C.Orientation { Val = spec.Horizontal ? C.OrientationValues.MaxMin : C.OrientationValues.MinMax }),
                    new C.Delete { Val = false },
                    new C.AxisPosition { Val = spec.Horizontal ? C.AxisPositionValues.Left : C.AxisPositionValues.Bottom },
                    new C.NumberingFormat { FormatCode = spec.Categories.Format, SourceLinked = false },
                    new C.MajorTickMark { Val = C.TickMarkValues.None },
                    new C.MinorTickMark { Val = C.TickMarkValues.None },
                    new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                    new C.ChartShapeProperties(new A.Outline(Fill("D4D0E3")) { Width = 9525 }),
                    Text(900, Muted),
                    new C.CrossingAxis { Val = valueAxisId },
                    new C.Crosses { Val = C.CrossesValues.AutoZero },
                    new C.AutoLabeled { Val = true },
                    new C.LabelAlignment { Val = C.LabelAlignmentValues.Center },
                    new C.LabelOffset { Val = 100 },
                    new C.NoMultiLevelLabels { Val = false }),
                new C.ValueAxis(
                    new C.AxisId { Val = valueAxisId },
                    new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
                    new C.Delete { Val = spec.Horizontal },
                    new C.AxisPosition { Val = spec.Horizontal ? C.AxisPositionValues.Bottom : C.AxisPositionValues.Left },
                    new C.MajorGridlines(new C.ChartShapeProperties(new A.Outline(Fill("EEEAF8")) { Width = 9525 })),
                    new C.NumberingFormat { FormatCode = spec.ValueFormat, SourceLinked = false },
                    new C.MajorTickMark { Val = C.TickMarkValues.None },
                    new C.MinorTickMark { Val = C.TickMarkValues.None },
                    new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                    new C.ChartShapeProperties(new A.Outline(new A.NoFill())),
                    Text(900, Muted),
                    new C.CrossingAxis { Val = categoryAxisId },
                    new C.Crosses { Val = C.CrossesValues.AutoZero },
                    new C.CrossBetween { Val = C.CrossBetweenValues.Between }));
        }

        plotArea.Append(new C.ShapeProperties(new A.NoFill(), new A.Outline(new A.NoFill())));

        var chart = new C.Chart(
            new C.Title(
                new C.ChartText(new C.RichText(
                    new A.BodyProperties(),
                    new A.ListStyle(),
                    new A.Paragraph(
                        new A.ParagraphProperties(new A.DefaultRunProperties(Fill(PrimaryDark)) { FontSize = 1200, Bold = true }),
                        new A.Run(new A.RunProperties(Fill(PrimaryDark)) { FontSize = 1200, Bold = true, Language = "vi-VN" }, new A.Text(spec.Title))))),
                new C.Overlay { Val = false }),
            new C.AutoTitleDeleted { Val = false },
            plotArea);

        if (spec.ShowLegend)
            chart.Append(new C.Legend(new C.LegendPosition { Val = spec.Doughnut ? C.LegendPositionValues.Right : C.LegendPositionValues.Bottom }, new C.Overlay { Val = false }, Text(900, "4B5563")));

        chart.Append(new C.PlotVisibleOnly { Val = true }, new C.DisplayBlanksAs { Val = C.DisplayBlanksAsValues.Gap });

        var chartSpace = new C.ChartSpace(
            new C.EditingLanguage { Val = "vi-VN" },
            new C.RoundedCorners { Val = false },
            chart,
            new C.ShapeProperties(Fill("FFFFFF"), new A.Outline(Fill(Line)) { Width = 9525 }),
            Text(1000, "374151"));

        chartSpace.AddNamespaceDeclaration("c", "http://schemas.openxmlformats.org/drawingml/2006/chart");
        chartSpace.AddNamespaceDeclaration("a", "http://schemas.openxmlformats.org/drawingml/2006/main");
        chartSpace.AddNamespaceDeclaration("r", "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
        return chartSpace;
    }
}
