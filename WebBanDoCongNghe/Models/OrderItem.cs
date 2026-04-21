using System.ComponentModel.DataAnnotations;

namespace WebBanDoCongNghe.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [Required]
        [StringLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [DataType(DataType.Currency)]
        public decimal UnitPrice { get; set; }

        [Range(1, 99)]
        public int Quantity { get; set; }

        [DataType(DataType.Currency)]
        public decimal LineTotal { get; set; }
    }
}
