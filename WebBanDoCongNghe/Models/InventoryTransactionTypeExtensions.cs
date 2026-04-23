namespace WebBanDoCongNghe.Models
{
    public static class InventoryTransactionTypeExtensions
    {
        public static string ToVietnamese(this InventoryTransactionType type)
        {
            return type switch
            {
                InventoryTransactionType.Import => "Nhập kho",
                InventoryTransactionType.Export => "Xuất kho",
                InventoryTransactionType.Adjustment => "Điều chỉnh",
                InventoryTransactionType.Return => "Hoàn kho",
                _ => type.ToString()
            };
        }
    }
}
