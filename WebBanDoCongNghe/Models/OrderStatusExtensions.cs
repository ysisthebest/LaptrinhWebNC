namespace WebBanDoCongNghe.Models
{
    public static class OrderStatusExtensions
    {
        public static string ToVietnamese(this OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => "Chờ xác nhận",
                OrderStatus.Processing => "Đang xử lý",
                OrderStatus.Completed => "Hoàn tất",
                OrderStatus.Cancelled => "Đã hủy",
                _ => status.ToString()
            };
        }
    }
}
