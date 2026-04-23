namespace WebBanDoCongNghe.ViewModels
{
    public class ForgotPasswordConfirmationViewModel
    {
        public string? ResetLink { get; set; }

        public string? ResetPath { get; set; }

        public int ExpiresInMinutes { get; set; }
    }
}
