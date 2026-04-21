using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDoCongNghe.Data;
using WebBanDoCongNghe.Extensions;

namespace WebBanDoCongNghe.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var isAdmin = User.IsInRole("Admin");
            var query = _context.Orders
                .Include(x => x.User)
                .Include(x => x.OrderItems)
                .AsQueryable();

            if (!isAdmin)
            {
                query = query.Where(x => x.UserId == userId.Value);
            }

            var orders = await query
                .OrderByDescending(x => x.CreatedAtUtc)
                .ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var order = await _context.Orders
                .Include(x => x.User)
                .Include(x => x.OrderItems)
                .ThenInclude(x => x.Product)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && order.UserId != userId.Value)
            {
                return Forbid();
            }

            return View(order);
        }
    }
}
