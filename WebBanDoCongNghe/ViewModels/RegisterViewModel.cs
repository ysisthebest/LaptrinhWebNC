using System.ComponentModel.DataAnnotations;

namespace WebBanDoCongNghe.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(120, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(50, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Tên đăng nhập")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [EmailAddress(ErrorMessage = "{0} không đúng định dạng email.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận chưa khớp.")]
        [Display(Name = "Xác nhận mật khẩu")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
