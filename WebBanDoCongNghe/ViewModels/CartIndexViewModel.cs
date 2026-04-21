using System.ComponentModel.DataAnnotations;
using WebBanDoCongNghe.Models;

namespace WebBanDoCongNghe.ViewModels
{
    public class CartIndexViewModel
    {
        public IReadOnlyList<CartItem> Items { get; set; } = [];
        public decimal Subtotal { get; set; }
    }
}
