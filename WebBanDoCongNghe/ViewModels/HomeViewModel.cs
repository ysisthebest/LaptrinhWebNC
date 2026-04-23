using WebBanDoCongNghe.Models;

namespace WebBanDoCongNghe.ViewModels
{
    public class HomeViewModel
    {
    public IReadOnlyList<Product> FeaturedProducts { get; set; } = [];
    public IReadOnlyList<Product> LatestProducts { get; set; } = [];
    public IReadOnlyList<string> Categories { get; set; } = [];
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
}
}
