using System.ComponentModel.DataAnnotations;
using WebBanDoCongNghe.Models;

namespace WebBanDoCongNghe.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(120, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Người nhận")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [Phone(ErrorMessage = "{0} không đúng định dạng.")]
        [Display(Name = "Số điện thoại")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(300, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Địa chỉ nhận hàng")]
        public string ShippingAddress { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Ghi chú")]
        public string? Note { get; set; }

        public IReadOnlyList<CartItem> Items { get; set; } = [];
        public decimal Subtotal { get; set; }
    }
}
