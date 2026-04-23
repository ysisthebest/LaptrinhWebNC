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
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Orders", "Admin");
            }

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
                .OrderBy(x => x.CreatedAtUtc)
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            if (User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var order = await _context.Orders
                .Include(x => x.OrderItems)
                .ThenInclude(x => x.Product)
                .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId.Value);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status != Models.OrderStatus.Pending)
            {
                TempData["ErrorMessage"] = "Chỉ có thể hủy đơn hàng khi đơn chưa được xử lý.";
                return RedirectToAction(nameof(Details), new { id });
            }

            foreach (var item in order.OrderItems)
            {
                if (item.Product == null)
                {
                    continue;
                }

                var stockBefore = item.Product.StockQuantity;
                var stockAfter = stockBefore + item.Quantity;
                item.Product.StockQuantity = stockAfter;

                _context.Add(new Models.InventoryTransaction
                {
                    ProductId = item.ProductId,
                    OrderId = order.Id,
                    TransactionType = Models.InventoryTransactionType.Return,
                    QuantityChange = item.Quantity,
                    StockBefore = stockBefore,
                    StockAfter = stockAfter,
                    Note = $"Hoàn kho do khách hàng hủy đơn {order.OrderNumber}.",
                    CreatedBy = User.Identity?.Name ?? "system",
                    CreatedAtUtc = DateTime.UtcNow
                });
            }

            order.Status = Models.OrderStatus.Cancelled;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đơn hàng đã được hủy thành công.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
