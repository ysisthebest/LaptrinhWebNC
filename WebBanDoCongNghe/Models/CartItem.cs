using System.ComponentModel.DataAnnotations;

namespace WebBanDoCongNghe.Models
{
    public class CartItem
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public ApplicationUser? User { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [Range(1, 99)]
        public int Quantity { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
