using WebBanDoCongNghe.Models;

namespace WebBanDoCongNghe.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalUsers { get; set; }
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal CompletedRevenue { get; set; }
        public IReadOnlyList<Order> LatestOrders { get; set; } = Array.Empty<Order>();
    }
}
