using WebBanDoCongNghe.Models;

namespace WebBanDoCongNghe.ViewModels
{
    public class ProductDetailsViewModel
    {
        public Product Product { get; set; } = new();
        public IReadOnlyList<Product> RelatedProducts { get; set; } = [];
        public IReadOnlyList<Product> SameBrandProducts { get; set; } = [];
        public int AvailableStock => Product.StockQuantity;
        public bool IsInStock => Product.StockQuantity > 0;
    }
}
