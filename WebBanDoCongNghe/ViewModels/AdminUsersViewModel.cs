using WebBanDoCongNghe.Models;

namespace WebBanDoCongNghe.ViewModels
{
    public class AdminUsersViewModel
    {
        public IReadOnlyList<ApplicationUser> Users { get; set; } = [];
    }
}
