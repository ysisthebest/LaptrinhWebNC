using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDoCongNghe.Data;
using WebBanDoCongNghe.Models;
using WebBanDoCongNghe.ViewModels;

namespace WebBanDoCongNghe.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var featuredProducts = await _context.Products
                .Include(p => p.CategoryEntity)
                .Where(p => p.IsFeatured)
                .OrderByDescending(p => p.CreatedAtUtc)
                .Take(6)
                .ToListAsync();

            var latestProducts = await _context.Products
                .Include(p => p.CategoryEntity)
                .OrderByDescending(p => p.CreatedAtUtc)
                .Take(8)
                .ToListAsync();

            var categories = await _context.Categories
                .Select(x => x.Name)
                .OrderBy(x => x)
                .ToListAsync();

            var model = new HomeViewModel
            {
                FeaturedProducts = featuredProducts,
                LatestProducts = latestProducts,
                Categories = categories,
                TotalCustomers = await _context.Users.CountAsync(x => x.Role != "Admin"),
                TotalProducts = await _context.Products.CountAsync(),
                TotalOrders = await _context.Orders.CountAsync()
            };

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
