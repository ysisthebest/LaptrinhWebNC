using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDoCongNghe.Data;
using WebBanDoCongNghe.Models;
using WebBanDoCongNghe.ViewModels;

namespace WebBanDoCongNghe.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

        public AdminController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var utcNow = DateTime.UtcNow;
            var startOfTodayUtc = utcNow.Date;
            var startOfMonthUtc = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var latestOrders = await _context.Orders
                .Include(x => x.User)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(5)
                .ToListAsync();

            var model = new AdminDashboardViewModel
            {
                TotalProducts = await _context.Products.CountAsync(),
                TotalUsers = await _context.Users.CountAsync(),
                TotalOrders = await _context.Orders.CountAsync(),
                PendingOrders = await _context.Orders.CountAsync(x => x.Status == OrderStatus.Pending),
                TotalRevenue = await _context.Orders
                    .Where(x => x.Status != OrderStatus.Cancelled)
                    .SumAsync(x => (decimal?)x.TotalAmount) ?? 0,
                MonthlyRevenue = await _context.Orders
                    .Where(x => x.Status != OrderStatus.Cancelled && x.CreatedAtUtc >= startOfMonthUtc)
                    .SumAsync(x => (decimal?)x.TotalAmount) ?? 0,
                TodayRevenue = await _context.Orders
                    .Where(x => x.Status != OrderStatus.Cancelled && x.CreatedAtUtc >= startOfTodayUtc)
                    .SumAsync(x => (decimal?)x.TotalAmount) ?? 0,
                CompletedRevenue = await _context.Orders
                    .Where(x => x.Status == OrderStatus.Completed)
                    .SumAsync(x => (decimal?)x.TotalAmount) ?? 0,
                LatestOrders = latestOrders
            };

            return View(model);
        }

        public async Task<IActionResult> Products(string? searchTerm, string? category, string? brand, bool inStockOnly = false)
        {
            searchTerm = searchTerm?.Trim();
            category = category?.Trim();
            brand = brand?.Trim();

            var productsQuery = _context.Products.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                productsQuery = productsQuery.Where(x =>
                    x.Name.Contains(searchTerm) ||
                    x.Brand.Contains(searchTerm) ||
                    x.Category.Contains(searchTerm) ||
                    x.Description.Contains(searchTerm));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                productsQuery = productsQuery.Where(x => x.Category == category);
            }

            if (!string.IsNullOrWhiteSpace(brand))
            {
                productsQuery = productsQuery.Where(x => x.Brand == brand);
            }

            if (inStockOnly)
            {
                productsQuery = productsQuery.Where(x => x.StockQuantity > 0);
            }

            var model = new AdminProductsIndexViewModel
            {
                Products = await productsQuery
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .ToListAsync(),
                Categories = await _context.Products.AsNoTracking()
                    .Select(x => x.Category)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync(),
                Brands = await _context.Products.AsNoTracking()
                    .Select(x => x.Brand)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync(),
                SearchTerm = searchTerm,
                Category = category,
                Brand = brand,
                InStockOnly = inStockOnly
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult CreateProduct()
        {
            return View(new ProductFormViewModel
            {
                ImageUrl = "https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=900&q=80"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(ProductFormViewModel model)
        {
            await ValidateProductNameAsync(model);
            await ValidateProductImageAsync(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var imageUrl = await ResolveImageUrlAsync(model.ImageUrl, model.ImageFile);

            var product = new Product
            {
                Name = model.Name.Trim(),
                Brand = model.Brand.Trim(),
                Category = model.Category.Trim(),
                Description = model.Description.Trim(),
                Price = model.Price,
                ImageUrl = imageUrl,
                StockQuantity = model.StockQuantity,
                IsFeatured = model.IsFeatured,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Da them san pham moi.";
            return RedirectToAction(nameof(Products));
        }

        [HttpGet]
        public async Task<IActionResult> EditProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            return View(MapToProductForm(product));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(int id, ProductFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            var existingProduct = await _context.Products.FindAsync(id);
            if (existingProduct == null)
            {
                return NotFound();
            }

            await ValidateProductNameAsync(model, existingProduct.Id);
            await ValidateProductImageAsync(model);

            if (!ModelState.IsValid)
            {
                model.ExistingImageUrl = existingProduct.ImageUrl;
                return View(model);
            }

            var oldImageUrl = existingProduct.ImageUrl;
            var newImageUrl = await ResolveImageUrlAsync(model.ImageUrl, model.ImageFile, oldImageUrl);

            existingProduct.Name = model.Name.Trim();
            existingProduct.Brand = model.Brand.Trim();
            existingProduct.Category = model.Category.Trim();
            existingProduct.Description = model.Description.Trim();
            existingProduct.Price = model.Price;
            existingProduct.ImageUrl = newImageUrl;
            existingProduct.StockQuantity = model.StockQuantity;
            existingProduct.IsFeatured = model.IsFeatured;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Da cap nhat san pham.";
            return RedirectToAction(nameof(Products));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                var hasOrderItems = await _context.OrderItems.AnyAsync(x => x.ProductId == id);
                if (hasOrderItems)
                {
                    TempData["ErrorMessage"] = "Khong the xoa san pham da ton tai trong don hang.";
                    return RedirectToAction(nameof(Products));
                }

                DeleteLocalImage(product.ImageUrl);
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Da xoa san pham.";
            }

            return RedirectToAction(nameof(Products));
        }

        public async Task<IActionResult> Orders(string? searchTerm, OrderStatus? status, DateTime? fromDate, DateTime? toDate)
        {
            searchTerm = searchTerm?.Trim();
            var ordersQuery = _context.Orders
                .Include(x => x.User)
                .Include(x => x.OrderItems)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                ordersQuery = ordersQuery.Where(x =>
                    x.OrderNumber.Contains(searchTerm) ||
                    x.CustomerName.Contains(searchTerm) ||
                    x.PhoneNumber.Contains(searchTerm));
            }

            if (status.HasValue)
            {
                ordersQuery = ordersQuery.Where(x => x.Status == status.Value);
            }

            if (fromDate.HasValue)
            {
                var from = fromDate.Value.Date;
                ordersQuery = ordersQuery.Where(x => x.CreatedAtUtc >= from);
            }

            if (toDate.HasValue)
            {
                var toExclusive = toDate.Value.Date.AddDays(1);
                ordersQuery = ordersQuery.Where(x => x.CreatedAtUtc < toExclusive);
            }

            var model = new AdminOrdersIndexViewModel
            {
                Orders = await ordersQuery
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .ToListAsync(),
                SearchTerm = searchTerm,
                Status = status,
                FromDate = fromDate?.Date,
                ToDate = toDate?.Date
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> RevenueReport(DateTime? fromDate, DateTime? toDate)
        {
            return View(await BuildRevenueReportAsync(fromDate, toDate));
        }

        [HttpGet]
        public async Task<IActionResult> ExportRevenueReport(DateTime? fromDate, DateTime? toDate)
        {
            var model = await BuildRevenueReportAsync(fromDate, toDate);
            var content = BuildRevenueReportExcel(model);
            var fileName = $"bao-cao-doanh-thu-{model.FromDate:yyyyMMdd}-{model.ToDate:yyyyMMdd}.xls";

            return File(Encoding.UTF8.GetBytes(content), "application/vnd.ms-excel; charset=utf-8", fileName);
        }

        [HttpGet]
        public async Task<IActionResult> PrintRevenueReport(DateTime? fromDate, DateTime? toDate)
        {
            return View(await BuildRevenueReportAsync(fromDate, toDate));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatus status, string? searchTerm, OrderStatus? currentStatus, DateTime? fromDate, DateTime? toDate)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            if (!CanTransition(order.Status, status))
            {
                TempData["ErrorMessage"] = "Khong the chuyen trang thai don hang theo cach nay.";
                return RedirectToAction(nameof(Orders), new { searchTerm, status = currentStatus, fromDate, toDate });
            }

            order.Status = status;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Da cap nhat trang thai don hang.";
            return RedirectToAction(nameof(Orders), new { searchTerm, status = currentStatus, fromDate, toDate });
        }

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            var model = new AdminUsersViewModel
            {
                Users = await _context.Users
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserRole(int id, string role)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (role is not ("Admin" or "Customer"))
            {
                TempData["ErrorMessage"] = "Vai tro khong hop le.";
                return RedirectToAction(nameof(Users));
            }

            user.Role = role;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Da cap nhat vai tro cho tai khoan {user.UserName}.";
            return RedirectToAction(nameof(Users));
        }

        private async Task ValidateProductNameAsync(ProductFormViewModel model, int? ignoreProductId = null)
        {
            var normalizedName = model.Name.Trim();
            var productExists = await _context.Products.AnyAsync(x =>
                x.Id != ignoreProductId &&
                x.Name.ToLower() == normalizedName.ToLower());

            if (productExists)
            {
                ModelState.AddModelError(nameof(model.Name), "Ten san pham da ton tai.");
            }
        }

        private async Task<AdminRevenueReportViewModel> BuildRevenueReportAsync(DateTime? fromDate, DateTime? toDate)
        {
            var today = DateTime.UtcNow.Date;
            var from = fromDate?.Date ?? today.AddDays(-13);
            var to = toDate?.Date ?? today;

            if (from > to)
            {
                (from, to) = (to, from);
            }

            var rangeEndExclusive = to.AddDays(1);

            var filteredOrders = await _context.Orders
                .AsNoTracking()
                .Where(x => x.CreatedAtUtc >= from && x.CreatedAtUtc < rangeEndExclusive)
                .ToListAsync();

            var filteredOrderIds = filteredOrders.Select(x => x.Id).ToList();

            var filteredOrderItems = await _context.OrderItems
                .AsNoTracking()
                .Where(x => filteredOrderIds.Contains(x.OrderId))
                .Join(
                    _context.Products.AsNoTracking(),
                    orderItem => orderItem.ProductId,
                    product => product.Id,
                    (orderItem, product) => new
                    {
                        orderItem.OrderId,
                        orderItem.ProductName,
                        orderItem.Quantity,
                        orderItem.LineTotal,
                        product.Category
                    })
                .ToListAsync();

            var revenueOrders = filteredOrders
                .Where(x => x.Status != OrderStatus.Cancelled)
                .ToList();

            var dailyRevenue = Enumerable.Range(0, (to - from).Days + 1)
                .Select(offset =>
                {
                    var date = from.AddDays(offset);
                    var ordersForDay = revenueOrders.Where(x => x.CreatedAtUtc.Date == date).ToList();
                    return new RevenuePointViewModel
                    {
                        Label = date.ToString("dd/MM"),
                        Revenue = ordersForDay.Sum(x => x.TotalAmount),
                        OrderCount = ordersForDay.Count
                    };
                })
                .ToList();

            var statusRevenue = filteredOrders
                .GroupBy(x => x.Status)
                .Select(group => new RevenueStatusViewModel
                {
                    Label = group.Key.ToVietnamese(),
                    Revenue = group.Where(x => x.Status != OrderStatus.Cancelled).Sum(x => x.TotalAmount),
                    OrderCount = group.Count(),
                    ToneClass = group.Key switch
                    {
                        OrderStatus.Completed => "tone-success",
                        OrderStatus.Processing => "tone-info",
                        OrderStatus.Pending => "tone-warning",
                        _ => "tone-muted"
                    }
                })
                .OrderByDescending(x => x.Revenue)
                .ThenByDescending(x => x.OrderCount)
                .ToList();

            var completedOrderIds = filteredOrders
                .Where(x => x.Status == OrderStatus.Completed)
                .Select(x => x.Id)
                .ToHashSet();

            var categoryRevenue = filteredOrderItems
                .Where(x => completedOrderIds.Contains(x.OrderId))
                .GroupBy(x => x.Category)
                .Select(group => new RevenueCategoryViewModel
                {
                    Category = group.Key,
                    Revenue = group.Sum(x => x.LineTotal),
                    QuantitySold = group.Sum(x => x.Quantity)
                })
                .OrderByDescending(x => x.Revenue)
                .Take(6)
                .ToList();

            var topProducts = filteredOrderItems
                .Where(x => completedOrderIds.Contains(x.OrderId))
                .GroupBy(x => new { x.ProductName, x.Category })
                .Select(group => new RevenueTopProductViewModel
                {
                    ProductName = group.Key.ProductName,
                    Category = group.Key.Category,
                    Revenue = group.Sum(x => x.LineTotal),
                    QuantitySold = group.Sum(x => x.Quantity)
                })
                .OrderByDescending(x => x.Revenue)
                .ThenByDescending(x => x.QuantitySold)
                .Take(8)
                .ToList();

            return new AdminRevenueReportViewModel
            {
                FromDate = from,
                ToDate = to,
                TotalOrders = filteredOrders.Count,
                CompletedOrders = filteredOrders.Count(x => x.Status == OrderStatus.Completed),
                PendingOrders = filteredOrders.Count(x => x.Status == OrderStatus.Pending || x.Status == OrderStatus.Processing),
                CancelledOrders = filteredOrders.Count(x => x.Status == OrderStatus.Cancelled),
                TotalRevenue = revenueOrders.Sum(x => x.TotalAmount),
                CompletedRevenue = filteredOrders.Where(x => x.Status == OrderStatus.Completed).Sum(x => x.TotalAmount),
                AverageOrderValue = revenueOrders.Count != 0 ? revenueOrders.Average(x => x.TotalAmount) : 0,
                MaxDailyRevenue = dailyRevenue.Count != 0 ? dailyRevenue.Max(x => x.Revenue) : 0,
                DailyRevenue = dailyRevenue,
                StatusRevenue = statusRevenue,
                CategoryRevenue = categoryRevenue,
                TopProducts = topProducts
            };
        }

        private static bool CanTransition(OrderStatus currentStatus, OrderStatus nextStatus)
        {
            if (currentStatus == nextStatus)
            {
                return true;
            }

            return currentStatus switch
            {
                OrderStatus.Pending => nextStatus is OrderStatus.Processing or OrderStatus.Completed or OrderStatus.Cancelled,
                OrderStatus.Processing => nextStatus is OrderStatus.Completed or OrderStatus.Cancelled,
                OrderStatus.Completed => false,
                OrderStatus.Cancelled => false,
                _ => false
            };
        }

        private static string BuildRevenueReportExcel(AdminRevenueReportViewModel model)
        {
            var culture = CultureInfo.InvariantCulture;
            var builder = new StringBuilder();

            builder.AppendLine("<html><head><meta charset=\"utf-8\" /></head><body>");
            builder.AppendLine($"<h2>Bao cao doanh thu tu {model.FromDate:dd/MM/yyyy} den {model.ToDate:dd/MM/yyyy}</h2>");
            builder.AppendLine("<table border=\"1\" cellspacing=\"0\" cellpadding=\"4\">");
            builder.AppendLine("<tr><th>Chi so</th><th>Gia tri</th></tr>");
            builder.AppendLine($"<tr><td>Tong don hang</td><td>{model.TotalOrders}</td></tr>");
            builder.AppendLine($"<tr><td>Don hoan tat</td><td>{model.CompletedOrders}</td></tr>");
            builder.AppendLine($"<tr><td>Don dang xu ly/cho</td><td>{model.PendingOrders}</td></tr>");
            builder.AppendLine($"<tr><td>Doanh thu</td><td>{model.TotalRevenue.ToString(culture)}</td></tr>");
            builder.AppendLine($"<tr><td>Gia tri trung binh/don</td><td>{model.AverageOrderValue.ToString(culture)}</td></tr>");
            builder.AppendLine("</table>");

            builder.AppendLine("<h3>Doanh thu theo ngay</h3>");
            builder.AppendLine("<table border=\"1\" cellspacing=\"0\" cellpadding=\"4\">");
            builder.AppendLine("<tr><th>Ngay</th><th>So don</th><th>Doanh thu</th></tr>");
            foreach (var item in model.DailyRevenue)
            {
                builder.AppendLine($"<tr><td>{item.Label}</td><td>{item.OrderCount}</td><td>{item.Revenue.ToString(culture)}</td></tr>");
            }
            builder.AppendLine("</table>");

            builder.AppendLine("<h3>Top san pham</h3>");
            builder.AppendLine("<table border=\"1\" cellspacing=\"0\" cellpadding=\"4\">");
            builder.AppendLine("<tr><th>San pham</th><th>Danh muc</th><th>So luong</th><th>Doanh thu</th></tr>");
            foreach (var item in model.TopProducts)
            {
                builder.AppendLine($"<tr><td>{System.Net.WebUtility.HtmlEncode(item.ProductName)}</td><td>{System.Net.WebUtility.HtmlEncode(item.Category)}</td><td>{item.QuantitySold}</td><td>{item.Revenue.ToString(culture)}</td></tr>");
            }
            builder.AppendLine("</table>");
            builder.AppendLine("</body></html>");

            return builder.ToString();
        }

        private ProductFormViewModel MapToProductForm(Product product)
        {
            return new ProductFormViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Category = product.Category,
                Description = product.Description,
                Price = product.Price,
                ImageUrl = product.ImageUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) ? string.Empty : product.ImageUrl,
                ExistingImageUrl = product.ImageUrl,
                StockQuantity = product.StockQuantity,
                IsFeatured = product.IsFeatured
            };
        }

        private async Task ValidateProductImageAsync(ProductFormViewModel model)
        {
            if (model.ImageFile == null && string.IsNullOrWhiteSpace(model.ImageUrl) && string.IsNullOrWhiteSpace(model.ExistingImageUrl))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Hay nhap URL anh hoac tai anh tu may.");
            }

            if (model.ImageFile != null)
            {
                var extension = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();
                if (!AllowedImageExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(model.ImageFile), "Chi chap nhan file anh jpg, jpeg, png, webp hoac gif.");
                }

                if (model.ImageFile.Length <= 0)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), "File anh khong hop le.");
                }

                if (model.ImageFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), "Dung luong anh toi da la 5MB.");
                }
            }

            await Task.CompletedTask;
        }

        private async Task<string> ResolveImageUrlAsync(string? inputImageUrl, IFormFile? imageFile, string? oldImageUrl = null)
        {
            if (imageFile == null)
            {
                return string.IsNullOrWhiteSpace(inputImageUrl) ? oldImageUrl ?? string.Empty : inputImageUrl.Trim();
            }

            var uploadsRoot = Path.Combine(_environment.WebRootPath, "uploads", "products");
            Directory.CreateDirectory(uploadsRoot);

            var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var absolutePath = Path.Combine(uploadsRoot, fileName);

            await using (var stream = System.IO.File.Create(absolutePath))
            {
                await imageFile.CopyToAsync(stream);
            }

            DeleteLocalImage(oldImageUrl);
            return $"/uploads/products/{fileName}";
        }

        private void DeleteLocalImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/uploads/products/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var relativePath = imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var absolutePath = Path.Combine(_environment.WebRootPath, relativePath);

            if (System.IO.File.Exists(absolutePath))
            {
                System.IO.File.Delete(absolutePath);
            }
        }
    }
}
