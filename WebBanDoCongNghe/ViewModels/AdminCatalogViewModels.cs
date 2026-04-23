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

    public class AdminInventoryViewModel
    {
        public IReadOnlyList<Product> Products { get; set; } = [];
        public IReadOnlyList<InventoryTransaction> Transactions { get; set; } = [];
        public IReadOnlyList<Product> ProductOptions { get; set; } = [];
        public string? SearchTerm { get; set; }
        public int? ProductId { get; set; }
    }

    public class AdminCategoriesViewModel
    {
        public IReadOnlyList<Category> Categories { get; set; } = [];
        public int? EditCategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class AdminUsersViewModel
    {
        public IReadOnlyList<ApplicationUser> Users { get; set; } = [];
    }
}
