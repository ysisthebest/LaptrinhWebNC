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

            var productsQuery = _context.Products
                .Include(x => x.CategoryEntity)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                productsQuery = productsQuery.Where(x =>
                    x.Name.Contains(searchTerm) ||
                    x.Brand.Contains(searchTerm) ||
                    (x.CategoryEntity != null && x.CategoryEntity.Name.Contains(searchTerm)) ||
                    x.Description.Contains(searchTerm));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                productsQuery = productsQuery.Where(x => x.CategoryEntity != null && x.CategoryEntity.Name == category);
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
                Categories = await _context.Categories.AsNoTracking()
                    .Select(x => x.Name)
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
        public async Task<IActionResult> Categories(int? editId = null)
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .ToListAsync();

            var model = new AdminCategoriesViewModel
            {
                Categories = categories
            };

            if (editId.HasValue)
            {
                var category = categories.FirstOrDefault(x => x.Id == editId.Value);
                if (category != null)
                {
                    model.EditCategoryId = category.Id;
                    model.Name = category.Name;
                    model.Description = category.Description;
                }
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            var model = new AdminUsersViewModel
            {
                Users = await _context.Users
                    .AsNoTracking()
                    .Where(x => x.Role == "Customer")
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserLock(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == id && x.Role == "Customer");
            if (user == null)
            {
                return NotFound();
            }

            user.IsLocked = !user.IsLocked;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = user.IsLocked
                ? $"Đã khóa tài khoản {user.UserName}."
                : $"Đã mở khóa tài khoản {user.UserName}.";

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(AdminCategoriesViewModel model)
        {
            await ValidateCategoryAsync(model.Name, null);

            if (!ModelState.IsValid)
            {
                model.Categories = await _context.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
                return View("Categories", model);
            }

            _context.Categories.Add(new Category
            {
                Name = model.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã thêm danh mục mới.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCategory(AdminCategoriesViewModel model)
        {
            if (!model.EditCategoryId.HasValue)
            {
                return RedirectToAction(nameof(Categories));
            }

            var category = await _context.Categories.FindAsync(model.EditCategoryId.Value);
            if (category == null)
            {
                return NotFound();
            }

            await ValidateCategoryAsync(model.Name, category.Id);

            if (!ModelState.IsValid)
            {
                model.Categories = await _context.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
                return View("Categories", model);
            }

            var newName = model.Name.Trim();

            category.Name = newName;
            category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã cập nhật danh mục.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            var hasProducts = await _context.Products.AnyAsync(x => x.CategoryId == category.Id);
            if (hasProducts)
            {
                TempData["ErrorMessage"] = "Không thể xóa danh mục đang có sản phẩm.";
                return RedirectToAction(nameof(Categories), new { editId = id });
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã xóa danh mục.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public async Task<IActionResult> Inventory(string? searchTerm, int? productId)
        {
            searchTerm = searchTerm?.Trim();

            var productsQuery = _context.Products
                .Include(x => x.CategoryEntity)
                .AsNoTracking()
                .AsQueryable();
            var transactionsQuery = _context.InventoryTransactions
                .Include(x => x.Product)
                .Include(x => x.Order)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                productsQuery = productsQuery.Where(x =>
                    x.Name.Contains(searchTerm) ||
                    x.Brand.Contains(searchTerm) ||
                    (x.CategoryEntity != null && x.CategoryEntity.Name.Contains(searchTerm)));

                transactionsQuery = transactionsQuery.Where(x =>
                    x.Product != null &&
                    (x.Product.Name.Contains(searchTerm) ||
                     x.Product.Brand.Contains(searchTerm) ||
                     (x.Product.CategoryEntity != null && x.Product.CategoryEntity.Name.Contains(searchTerm))));
            }

            if (productId.HasValue)
            {
                productsQuery = productsQuery.Where(x => x.Id == productId.Value);
                transactionsQuery = transactionsQuery.Where(x => x.ProductId == productId.Value);
            }

            var model = new AdminInventoryViewModel
            {
                Products = await productsQuery
                    .OrderBy(x => x.Name)
                    .ToListAsync(),
                Transactions = await transactionsQuery
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .Take(40)
                    .ToListAsync(),
                ProductOptions = await _context.Products.AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync(),
                SearchTerm = searchTerm,
                ProductId = productId
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInventory(int productId, InventoryTransactionType transactionType, int quantity, string? note)
        {
            if (quantity <= 0)
            {
                TempData["ErrorMessage"] = "Số lượng thao tác phải lớn hơn 0.";
                return RedirectToAction(nameof(Inventory), new { productId });
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            var stockBefore = product.StockQuantity;
            var stockAfter = stockBefore;

            switch (transactionType)
            {
                case InventoryTransactionType.Import:
                case InventoryTransactionType.Return:
                    stockAfter += quantity;
                    break;
                case InventoryTransactionType.Export:
                    if (stockBefore < quantity)
                    {
                        TempData["ErrorMessage"] = "Tồn kho không đủ để xuất.";
                        return RedirectToAction(nameof(Inventory), new { productId });
                    }

                    stockAfter -= quantity;
                    break;
                case InventoryTransactionType.Adjustment:
                    stockAfter = quantity;
                    break;
                default:
                    TempData["ErrorMessage"] = "Loại giao dịch kho không hợp lệ.";
                    return RedirectToAction(nameof(Inventory), new { productId });
            }

            var quantityChange = transactionType == InventoryTransactionType.Adjustment
                ? stockAfter - stockBefore
                : stockAfter - stockBefore;

            if (quantityChange == 0)
            {
                TempData["ErrorMessage"] = "Tồn kho không thay đổi.";
                return RedirectToAction(nameof(Inventory), new { productId });
            }

            product.StockQuantity = stockAfter;
            AddInventoryTransaction(product, transactionType, quantityChange, stockBefore, stockAfter, note);

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật tồn kho cho {product.Name}.";
            return RedirectToAction(nameof(Inventory), new { productId });
        }

        [HttpGet]
        public async Task<IActionResult> CreateProduct()
        {
            var model = new ProductFormViewModel
            {
                ImageUrl = "https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=900&q=80"
            };

            await LoadProductFormCategoriesAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(ProductFormViewModel model)
        {
            await ValidateProductNameAsync(model);
            await ValidateProductCategoryAsync(model);
            await ValidateProductImageAsync(model);

            if (!ModelState.IsValid)
            {
                await LoadProductFormCategoriesAsync(model);
                return View(model);
            }

            var imageUrl = await ResolveImageUrlAsync(model.ImageUrl, model.ImageFile);
            var category = await _context.Categories.FirstAsync(x => x.Name == model.Category.Trim());

            var product = new Product
            {
                Name = model.Name.Trim(),
                Brand = model.Brand.Trim(),
                CategoryId = category.Id,
                Description = model.Description.Trim(),
                Price = model.Price,
                ImageUrl = imageUrl,
                StockQuantity = model.StockQuantity,
                IsFeatured = model.IsFeatured,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            if (product.StockQuantity > 0)
            {
                AddInventoryTransaction(
                    product,
                    InventoryTransactionType.Import,
                    product.StockQuantity,
                    0,
                    product.StockQuantity,
                    "Khởi tạo tồn kho khi thêm sản phẩm mới.");
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = "Đã thêm sản phẩm mới.";
            return RedirectToAction(nameof(Products));
        }

        [HttpGet]
        public async Task<IActionResult> EditProduct(int id)
        {
            var product = await _context.Products
                .Include(x => x.CategoryEntity)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            var model = MapToProductForm(product);
            await LoadProductFormCategoriesAsync(model);
            return View(model);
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
            await ValidateProductCategoryAsync(model);
            await ValidateProductImageAsync(model);

            if (!ModelState.IsValid)
            {
                model.ExistingImageUrl = existingProduct.ImageUrl;
                await LoadProductFormCategoriesAsync(model);
                return View(model);
            }

            var oldImageUrl = existingProduct.ImageUrl;
            var newImageUrl = await ResolveImageUrlAsync(model.ImageUrl, model.ImageFile, oldImageUrl);

            var categoryEntity = await _context.Categories.FirstAsync(x => x.Name == model.Category.Trim());

            existingProduct.Name = model.Name.Trim();
            existingProduct.Brand = model.Brand.Trim();
            existingProduct.CategoryId = categoryEntity.Id;
            existingProduct.Description = model.Description.Trim();
            existingProduct.Price = model.Price;
            existingProduct.ImageUrl = newImageUrl;
            var previousStock = existingProduct.StockQuantity;
            existingProduct.StockQuantity = model.StockQuantity;
            existingProduct.IsFeatured = model.IsFeatured;

            if (previousStock != existingProduct.StockQuantity)
            {
                AddInventoryTransaction(
                    existingProduct,
                    InventoryTransactionType.Adjustment,
                    existingProduct.StockQuantity - previousStock,
                    previousStock,
                    existingProduct.StockQuantity,
                    "Cập nhật tồn kho trong form sửa sản phẩm.");
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã cập nhật sản phẩm.";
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
                    TempData["ErrorMessage"] = "Không thể xóa sản phẩm đã tồn tại trong đơn hàng.";
                    return RedirectToAction(nameof(Products));
                }

                DeleteLocalImage(product.ImageUrl);
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa sản phẩm.";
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
                    .OrderBy(x => x.CreatedAtUtc)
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
            var order = await _context.Orders
                .Include(x => x.OrderItems)
                .ThenInclude(x => x.Product)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (order == null)
            {
                return NotFound();
            }

            if (!CanTransition(order.Status, status))
            {
                TempData["ErrorMessage"] = "Không thể chuyển trạng thái đơn hàng theo cách này.";
                return RedirectToAction(nameof(Orders), new { searchTerm, status = currentStatus, fromDate, toDate });
            }

            if (status == OrderStatus.Cancelled)
            {
                foreach (var item in order.OrderItems)
                {
                    if (item.Product == null)
                    {
                        continue;
                    }

                    var stockBefore = item.Product.StockQuantity;
                    var stockAfter = stockBefore + item.Quantity;
                    item.Product.StockQuantity = stockAfter;

                    AddInventoryTransaction(
                        item.Product,
                        InventoryTransactionType.Return,
                        item.Quantity,
                        stockBefore,
                        stockAfter,
                        $"Hoàn kho do hủy đơn {order.OrderNumber}.",
                        order.Id);
                }
            }

            order.Status = status;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã cập nhật trạng thái đơn hàng.";
            return RedirectToAction(nameof(Orders), new { searchTerm, status = currentStatus, fromDate, toDate });
        }

        private async Task ValidateProductNameAsync(ProductFormViewModel model, int? ignoreProductId = null)
        {
            var normalizedName = model.Name.Trim();
            var productExists = await _context.Products.AnyAsync(x =>
                x.Id != ignoreProductId &&
                x.Name.ToLower() == normalizedName.ToLower());

            if (productExists)
            {
                ModelState.AddModelError(nameof(model.Name), "Tên sản phẩm đã tồn tại.");
            }
        }

        private async Task ValidateProductCategoryAsync(ProductFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Category))
            {
                ModelState.AddModelError(nameof(model.Category), "Hãy chọn danh mục.");
                return;
            }

            var categoryName = model.Category.Trim();
            var categoryExists = await _context.Categories.AnyAsync(x => x.Name == categoryName);
            if (!categoryExists)
            {
                ModelState.AddModelError(nameof(model.Category), "Danh mục không tồn tại.");
            }
        }

        private async Task ValidateCategoryAsync(string? categoryName, int? ignoreCategoryId)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                ModelState.AddModelError(nameof(AdminCategoriesViewModel.Name), "Tên danh mục là bắt buộc.");
                return;
            }

            var normalizedName = categoryName.Trim();
            if (normalizedName.Length > 100)
            {
                ModelState.AddModelError(nameof(AdminCategoriesViewModel.Name), "Tên danh mục tối đa 100 ký tự.");
                return;
            }

            var duplicated = await _context.Categories.AnyAsync(x =>
                x.Id != ignoreCategoryId &&
                x.Name.ToLower() == normalizedName.ToLower());

            if (duplicated)
            {
                ModelState.AddModelError(nameof(AdminCategoriesViewModel.Name), "Tên danh mục đã tồn tại.");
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
                    _context.Products.AsNoTracking().Include(p => p.CategoryEntity),
                    orderItem => orderItem.ProductId,
                    product => product.Id,
                    (orderItem, product) => new
                    {
                        orderItem.OrderId,
                        orderItem.ProductName,
                        orderItem.Quantity,
                        orderItem.LineTotal,
                        Category = product.CategoryEntity != null ? product.CategoryEntity.Name : string.Empty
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
            builder.AppendLine($"<h2>Báo cáo doanh thu từ {model.FromDate:dd/MM/yyyy} đến {model.ToDate:dd/MM/yyyy}</h2>");
            builder.AppendLine("<table border=\"1\" cellspacing=\"0\" cellpadding=\"4\">");
            builder.AppendLine("<tr><th>Chỉ số</th><th>Giá trị</th></tr>");
            builder.AppendLine($"<tr><td>Tổng đơn hàng</td><td>{model.TotalOrders}</td></tr>");
            builder.AppendLine($"<tr><td>Đơn hoàn tất</td><td>{model.CompletedOrders}</td></tr>");
            builder.AppendLine($"<tr><td>Đơn đang xử lý/chờ</td><td>{model.PendingOrders}</td></tr>");
            builder.AppendLine($"<tr><td>Doanh thu</td><td>{model.TotalRevenue.ToString(culture)}</td></tr>");
            builder.AppendLine($"<tr><td>Giá trị trung bình/đơn</td><td>{model.AverageOrderValue.ToString(culture)}</td></tr>");
            builder.AppendLine("</table>");

            builder.AppendLine("<h3>Doanh thu theo ngày</h3>");
            builder.AppendLine("<table border=\"1\" cellspacing=\"0\" cellpadding=\"4\">");
            builder.AppendLine("<tr><th>Ngày</th><th>Số đơn</th><th>Doanh thu</th></tr>");
            foreach (var item in model.DailyRevenue)
            {
                builder.AppendLine($"<tr><td>{item.Label}</td><td>{item.OrderCount}</td><td>{item.Revenue.ToString(culture)}</td></tr>");
            }
            builder.AppendLine("</table>");

            builder.AppendLine("<h3>Top sản phẩm</h3>");
            builder.AppendLine("<table border=\"1\" cellspacing=\"0\" cellpadding=\"4\">");
            builder.AppendLine("<tr><th>Sản phẩm</th><th>Danh mục</th><th>Số lượng</th><th>Doanh thu</th></tr>");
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
                Category = product.CategoryEntity?.Name ?? string.Empty,
                Description = product.Description,
                Price = product.Price,
                ImageUrl = product.ImageUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) ? string.Empty : product.ImageUrl,
                ExistingImageUrl = product.ImageUrl,
                StockQuantity = product.StockQuantity,
                IsFeatured = product.IsFeatured
            };
        }

        private async Task LoadProductFormCategoriesAsync(ProductFormViewModel model)
        {
            model.Categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => x.Name)
                .ToListAsync();
        }

        private async Task ValidateProductImageAsync(ProductFormViewModel model)
        {
            if (model.ImageFile == null && string.IsNullOrWhiteSpace(model.ImageUrl) && string.IsNullOrWhiteSpace(model.ExistingImageUrl))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Hãy nhập URL ảnh hoặc tải ảnh từ máy.");
            }

            if (model.ImageFile != null)
            {
                var extension = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();
                if (!AllowedImageExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(model.ImageFile), "Chỉ chấp nhận file ảnh jpg, jpeg, png, webp hoặc gif.");
                }

                if (model.ImageFile.Length <= 0)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), "File ảnh không hợp lệ.");
                }

                if (model.ImageFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), "Dung lượng ảnh tối đa là 5MB.");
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

        private void AddInventoryTransaction(
            Product product,
            InventoryTransactionType transactionType,
            int quantityChange,
            int stockBefore,
            int stockAfter,
            string? note,
            int? orderId = null)
        {
            _context.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductId = product.Id,
                OrderId = orderId,
                TransactionType = transactionType,
                QuantityChange = quantityChange,
                StockBefore = stockBefore,
                StockAfter = stockAfter,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                CreatedBy = User.Identity?.Name ?? "admin",
                CreatedAtUtc = DateTime.UtcNow
            });
        }
    }
}
