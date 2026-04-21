using System.ComponentModel.DataAnnotations;

namespace WebBanDoCongNghe.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [Display(Name = "Tên đăng nhập hoặc email")]
        public string UserNameOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool RememberMe { get; set; }
    }
}
