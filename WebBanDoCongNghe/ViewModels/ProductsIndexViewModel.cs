using WebBanDoCongNghe.Models;

namespace WebBanDoCongNghe.ViewModels
{
    public class ProductsIndexViewModel
    {
        public IReadOnlyList<Product> Products { get; set; } = [];
        public IReadOnlyList<string> Categories { get; set; } = [];
        public string? SearchTerm { get; set; }
        public string? Category { get; set; }
        public string? Brand { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool InStockOnly { get; set; }
        public string SortOrder { get; set; } = "featured";
        public int TotalProducts { get; set; }
        public IReadOnlyList<string> Brands { get; set; } = [];
    }
}
