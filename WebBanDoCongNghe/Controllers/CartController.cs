using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDoCongNghe.Data;
using WebBanDoCongNghe.Extensions;
using WebBanDoCongNghe.Models;
using WebBanDoCongNghe.ViewModels;

namespace WebBanDoCongNghe.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var blocked = BlockAdminCartAccess();
            if (blocked != null)
            {
                return blocked;
            }

            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var items = await GetCartItemsAsync(userId.Value);
            var model = new CartIndexViewModel
            {
                Items = items,
                Subtotal = items.Sum(x => (x.Product?.Price ?? 0) * x.Quantity)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
        {
            var blocked = BlockAdminCartAccess();
            if (blocked != null)
            {
                return blocked;
            }

            var userId = User.GetUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account", new
                {
                    returnUrl = returnUrl ?? Url.Action("Details", "Products", new { id = productId })
                });
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            if (product.StockQuantity <= 0)
            {
                TempData["ErrorMessage"] = "Sản phẩm hiện đã hết hàng.";
                return Redirect(returnUrl ?? Url.Action("Details", "Products", new { id = productId })!);
            }

            quantity = Math.Max(1, quantity);
            var cartItem = await _context.CartItems.FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId);

            if (cartItem == null)
            {
                cartItem = new CartItem
                {
                    ProductId = productId,
                    UserId = userId.Value,
                    Quantity = Math.Min(quantity, product.StockQuantity)
                };
                _context.CartItems.Add(cartItem);
            }
            else
            {
                cartItem.Quantity = Math.Min(cartItem.Quantity + quantity, product.StockQuantity);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã thêm {product.Name} vào giỏ hàng.";

            return Redirect(returnUrl ?? Url.Action("Index")!);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int itemId, int quantity)
        {
            var blocked = BlockAdminCartAccess();
            if (blocked != null)
            {
                return blocked;
            }

            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var item = await _context.CartItems
                .Include(x => x.Product)
                .FirstOrDefaultAsync(x => x.Id == itemId && x.UserId == userId);

            if (item == null)
            {
                return NotFound();
            }

            if (quantity <= 0)
            {
                _context.CartItems.Remove(item);
            }
            else
            {
                item.Quantity = Math.Min(quantity, item.Product?.StockQuantity ?? quantity);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã cập nhật giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int itemId)
        {
            var blocked = BlockAdminCartAccess();
            if (blocked != null)
            {
                return blocked;
            }

            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var item = await _context.CartItems.FirstOrDefaultAsync(x => x.Id == itemId && x.UserId == userId);
            if (item != null)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var blocked = BlockAdminCartAccess();
            if (blocked != null)
            {
                return blocked;
            }

            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var items = await GetCartItemsAsync(userId.Value);
            if (items.Count == 0)
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.Users.FindAsync(userId.Value);
            var model = new CheckoutViewModel
            {
                CustomerName = user?.FullName ?? string.Empty,
                Items = items,
                Subtotal = items.Sum(x => (x.Product?.Price ?? 0) * x.Quantity)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var blocked = BlockAdminCartAccess();
            if (blocked != null)
            {
                return blocked;
            }

            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var items = await GetCartItemsAsync(userId.Value);
            if (items.Count == 0)
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var item in items)
            {
                if (item.Product == null || item.Product.StockQuantity < item.Quantity)
                {
                    ModelState.AddModelError(string.Empty, $"Sản phẩm {item.Product?.Name ?? "không xác định"} không đủ số lượng tồn.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.Items = items;
                model.Subtotal = items.Sum(x => (x.Product?.Price ?? 0) * x.Quantity);
                return View(model);
            }

            var executionStrategy = _context.Database.CreateExecutionStrategy();
            Order? order = null;

            try
            {
                await executionStrategy.ExecuteAsync(async () =>
                {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                var checkoutItems = await _context.CartItems
                    .Include(x => x.Product)
                    .Where(x => x.UserId == userId.Value)
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .ToListAsync();

                if (checkoutItems.Count == 0)
                {
                    throw new InvalidOperationException("Giỏ hàng của bạn đang trống.");
                }

                foreach (var item in checkoutItems)
                {
                    if (item.Product == null || item.Product.StockQuantity < item.Quantity)
                    {
                        throw new InvalidOperationException($"Sản phẩm {item.Product?.Name ?? "không xác định"} không đủ số lượng tồn.");
                    }
                }

                order = new Order
                {
                    OrderNumber = $"DH{DateTime.UtcNow:yyyyMMddHHmmss}",
                    UserId = userId.Value,
                    CustomerName = model.CustomerName.Trim(),
                    PhoneNumber = model.PhoneNumber.Trim(),
                    ShippingAddress = model.ShippingAddress.Trim(),
                    Note = model.Note?.Trim(),
                    TotalAmount = checkoutItems.Sum(x => (x.Product?.Price ?? 0) * x.Quantity),
                    Status = OrderStatus.Pending
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                foreach (var item in checkoutItems)
                {
                    var stockBefore = item.Product!.StockQuantity;
                    var stockAfter = stockBefore - item.Quantity;
                    item.Product.StockQuantity = stockAfter;
                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        ProductName = item.Product.Name,
                        UnitPrice = item.Product.Price,
                        Quantity = item.Quantity,
                        LineTotal = item.Product.Price * item.Quantity
                    });

                    _context.InventoryTransactions.Add(new InventoryTransaction
                    {
                        ProductId = item.ProductId,
                        OrderId = order.Id,
                        TransactionType = InventoryTransactionType.Export,
                        QuantityChange = -item.Quantity,
                        StockBefore = stockBefore,
                        StockAfter = stockAfter,
                        Note = $"Xuất kho cho đơn hàng {order.OrderNumber}.",
                        CreatedBy = User.Identity?.Name ?? "system",
                        CreatedAtUtc = DateTime.UtcNow
                    });
                }

                _context.CartItems.RemoveRange(checkoutItems);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                });
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                model.Items = await GetCartItemsAsync(userId.Value);
                model.Subtotal = model.Items.Sum(x => (x.Product?.Price ?? 0) * x.Quantity);
                return View(model);
            }

            TempData["SuccessMessage"] = $"Đặt hàng thành công. Mã đơn của bạn là {order!.OrderNumber}.";
            return RedirectToAction("Details", "Orders", new { id = order!.Id });
        }

        private async Task<List<CartItem>> GetCartItemsAsync(int userId)
        {
            return await _context.CartItems
                .Include(x => x.Product)
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .ToListAsync();
        }

        private IActionResult? BlockAdminCartAccess()
        {
            if (!User.IsInRole("Admin"))
            {
                return null;
            }

            TempData["ErrorMessage"] = "Tài khoản quản trị không sử dụng giỏ hàng.";
            return RedirectToAction("Index", "Admin");
        }
    }
}
