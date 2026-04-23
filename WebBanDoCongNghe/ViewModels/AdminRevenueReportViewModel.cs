namespace WebBanDoCongNghe.ViewModels
{
    public class AdminRevenueReportViewModel
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int TotalOrders { get; set; }
        public int CompletedOrders { get; set; }
        public int PendingOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal CompletedRevenue { get; set; }
        public decimal AverageOrderValue { get; set; }
        public decimal MaxDailyRevenue { get; set; }
        public bool HasData => TotalOrders > 0;
        public IReadOnlyList<RevenuePointViewModel> DailyRevenue { get; set; } = [];
        public IReadOnlyList<RevenueStatusViewModel> StatusRevenue { get; set; } = [];
        public IReadOnlyList<RevenueCategoryViewModel> CategoryRevenue { get; set; } = [];
        public IReadOnlyList<RevenueTopProductViewModel> TopProducts { get; set; } = [];
    }

    public class RevenuePointViewModel
    {
        public string Label { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
    }

    public class RevenueStatusViewModel
    {
        public string Label { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
        public string ToneClass { get; set; } = string.Empty;
    }

    public class RevenueCategoryViewModel
    {
        public string Category { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int QuantitySold { get; set; }
    }

    public class RevenueTopProductViewModel
    {
        public string ProductName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int QuantitySold { get; set; }
    }
}
