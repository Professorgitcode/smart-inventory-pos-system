
namespace backend.DTOs
{
    public class DashboardDto
    {
        public decimal TotalSales { get; set; }
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public string Forecast { get; set; }

      public List<SalesTrendDto> SalesTrend { get; set; }

        public List<RecentOrderDto> RecentOrders { get; set; }
    }
}