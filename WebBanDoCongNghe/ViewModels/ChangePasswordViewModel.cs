using System.ComponentModel.DataAnnotations;

namespace WebBanDoCongNghe.ViewModels
{
    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu hiện tại")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận chưa khớp.")]
        [Display(Name = "Xác nhận mật khẩu mới")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
