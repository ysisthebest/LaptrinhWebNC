using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDoCongNghe.Data;
using WebBanDoCongNghe.ViewModels;

namespace WebBanDoCongNghe.Controllers
{
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
            string? searchTerm,
            string? category,
            string? brand,
            decimal? minPrice,
            decimal? maxPrice,
            bool inStockOnly = false,
            string sortOrder = "featured")
        {
            searchTerm = searchTerm?.Trim();
            category = category?.Trim();
            brand = brand?.Trim();

            var productsQuery = _context.Products
                .Include(p => p.CategoryEntity)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                productsQuery = productsQuery.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    p.Brand.Contains(searchTerm) ||
                    (p.CategoryEntity != null && p.CategoryEntity.Name.Contains(searchTerm)) ||
                    p.Description.Contains(searchTerm));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                productsQuery = productsQuery.Where(p => p.CategoryEntity != null && p.CategoryEntity.Name == category);
            }

            if (!string.IsNullOrWhiteSpace(brand))
            {
                productsQuery = productsQuery.Where(p => p.Brand == brand);
            }

            if (minPrice.HasValue)
            {
                productsQuery = productsQuery.Where(p => p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                productsQuery = productsQuery.Where(p => p.Price <= maxPrice.Value);
            }

            if (inStockOnly)
            {
                productsQuery = productsQuery.Where(p => p.StockQuantity > 0);
            }

            productsQuery = sortOrder switch
            {
                "name-asc" => productsQuery.OrderBy(p => p.Name),
                "name-desc" => productsQuery.OrderByDescending(p => p.Name),
                "price-asc" => productsQuery.OrderBy(p => p.Price),
                "price-desc" => productsQuery.OrderByDescending(p => p.Price),
                "stock-desc" => productsQuery.OrderByDescending(p => p.StockQuantity).ThenBy(p => p.Name),
                "newest" => productsQuery.OrderByDescending(p => p.CreatedAtUtc),
                _ => productsQuery.OrderByDescending(p => p.IsFeatured)
                    .ThenByDescending(p => p.StockQuantity > 0)
                    .ThenBy(p => p.Name)
            };

            var model = new ProductsIndexViewModel
            {
                Products = await productsQuery.ToListAsync(),
                Categories = await _context.Categories.AsNoTracking()
                    .Select(x => x.Name)
                    .OrderBy(x => x)
                    .ToListAsync(),
                Brands = await _context.Products.AsNoTracking()
                    .Select(p => p.Brand)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync(),
                SearchTerm = searchTerm,
                Category = category,
                Brand = brand,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                InStockOnly = inStockOnly,
                SortOrder = sortOrder
            };

            model.TotalProducts = model.Products.Count;

            return View(model);
        }

        public async Task<IActionResult> Categories()
        {
            var categoryEntities = await _context.Categories
                .Include(c => c.Products)
                .AsNoTracking()
                .ToListAsync();

            var categories = categoryEntities
                .Select(category => new ProductCategorySummaryViewModel
                {
                    Name = category.Name,
                    ProductCount = category.Products.Count,
                    InStockCount = category.Products.Count(p => p.StockQuantity > 0),
                    FeaturedCount = category.Products.Count(p => p.IsFeatured),
                    MinPrice = category.Products.Count != 0 ? category.Products.Min(p => p.Price) : 0,
                    MaxPrice = category.Products.Count != 0 ? category.Products.Max(p => p.Price) : 0,
                    CoverImageUrl = category.Products
                        .OrderByDescending(p => p.IsFeatured)
                        .ThenByDescending(p => p.CreatedAtUtc)
                        .Select(p => p.ImageUrl)
                        .FirstOrDefault() ?? "/uploads/products/logo-shop.png",
                    Brands = category.Products.Select(p => p.Brand)
                        .Distinct()
                        .OrderBy(x => x)
                        .Take(4)
                        .ToList()
                })
                .OrderByDescending(x => x.ProductCount)
                .ThenBy(x => x.Name)
                .ToList();

            var model = new ProductCategoriesViewModel
            {
                Categories = categories,
                TotalCategories = categories.Count,
                TotalProducts = categories.Sum(x => x.ProductCount),
                TotalFeaturedProducts = categories.Sum(x => x.FeaturedCount)
            };

            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.CategoryEntity)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            var relatedProducts = await _context.Products
                .Include(p => p.CategoryEntity)
                .AsNoTracking()
                .Where(p => p.CategoryId == product.CategoryId && p.Id != id)
                .OrderByDescending(p => p.IsFeatured)
                .ThenBy(p => p.Name)
                .Take(4)
                .ToListAsync();

            var sameBrandProducts = await _context.Products
                .Include(p => p.CategoryEntity)
                .AsNoTracking()
                .Where(p => p.Brand == product.Brand && p.Id != id)
                .OrderByDescending(p => p.CreatedAtUtc)
                .ThenBy(p => p.Name)
                .Take(4)
                .ToListAsync();

            return View(new ProductDetailsViewModel
            {
                Product = product,
                RelatedProducts = relatedProducts,
                SameBrandProducts = sameBrandProducts
            });
        }
    }
}
