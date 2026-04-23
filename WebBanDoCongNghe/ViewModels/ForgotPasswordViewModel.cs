using System.ComponentModel.DataAnnotations;

namespace WebBanDoCongNghe.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [Display(Name = "Tên đăng nhập hoặc email")]
        public string UserNameOrEmail { get; set; } = string.Empty;
    }
}
