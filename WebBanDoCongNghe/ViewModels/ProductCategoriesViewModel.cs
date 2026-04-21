namespace WebBanDoCongNghe.ViewModels
{
    public class ProductCategoriesViewModel
    {
        public IReadOnlyList<ProductCategorySummaryViewModel> Categories { get; set; } = [];
        public int TotalCategories { get; set; }
        public int TotalProducts { get; set; }
        public int TotalFeaturedProducts { get; set; }
    }

    public class ProductCategorySummaryViewModel
    {
        public string Name { get; set; } = string.Empty;
        public int ProductCount { get; set; }
        public int InStockCount { get; set; }
        public int FeaturedCount { get; set; }
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public string CoverImageUrl { get; set; } = string.Empty;
        public IReadOnlyList<string> Brands { get; set; } = [];
    }
}
