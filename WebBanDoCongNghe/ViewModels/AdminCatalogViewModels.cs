using WebBanDoCongNghe.Models;

namespace WebBanDoCongNghe.ViewModels
{
    public class AdminProductsIndexViewModel
    {
        public IReadOnlyList<Product> Products { get; set; } = [];
        public IReadOnlyList<string> Categories { get; set; } = [];
        public IReadOnlyList<string> Brands { get; set; } = [];
        public string? SearchTerm { get; set; }
        public string? Category { get; set; }
        public string? Brand { get; set; }
        public bool InStockOnly { get; set; }
    }

    public class AdminOrdersIndexViewModel
    {
        public IReadOnlyList<Order> Orders { get; set; } = [];
        public string? SearchTerm { get; set; }
        public OrderStatus? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
