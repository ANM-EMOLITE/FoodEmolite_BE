using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FoodEmolite.Application.DTOs.Revenue
{
    public class AgentRevenueResponseDto
    {
        public int TotalOrders { get; set; }
        public int TotalCancelledOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalCost { get; set; }
        public decimal TotalProfit { get; set; }

        public List<RevenueLineChartDto> LineChart { get; set; } = [];
        public List<RevenuePieChartDto> PieChart { get; set; } = [];
        public List<RevenueHourDto> PeakHours { get; set; } = [];
    }

    public class RevenueHourDto
    {
        public int Hour { get; set; }
        public int Orders { get; set; }
        public decimal Revenue { get; set; }
    }
}
