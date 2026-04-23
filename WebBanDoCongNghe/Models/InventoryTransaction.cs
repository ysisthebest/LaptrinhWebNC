using System.ComponentModel.DataAnnotations;

namespace WebBanDoCongNghe.Models
{
    public class InventoryTransaction
    {
        public int Id { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public int? OrderId { get; set; }
        public Order? Order { get; set; }

        public InventoryTransactionType TransactionType { get; set; }

        public int QuantityChange { get; set; }

        public int StockBefore { get; set; }

        public int StockAfter { get; set; }

        [StringLength(250)]
        public string? Note { get; set; }

        [StringLength(100)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
