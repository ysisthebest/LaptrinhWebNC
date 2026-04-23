using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using WebBanDoCongNghe.Data;
using WebBanDoCongNghe.Extensions;
using WebBanDoCongNghe.Models;
using WebBanDoCongNghe.ViewModels;

namespace WebBanDoCongNghe.Controllers
{
    public class AccountController : Controller
    {
        private const int ResetPasswordTokenMinutes = 15;
        private const string ResetPasswordCacheKeyPrefix = "reset-password:";

        private readonly AppDbContext _context;
        private readonly IDistributedCache _cache;
        private static readonly PasswordHasher<ApplicationUser> PasswordHasher = new();

        public AccountController(AppDbContext context, IDistributedCache cache)
        {
            _context = context;
            _cache = cache;
        }

        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            var normalizedUserName = model.UserName.Trim();
            var normalizedEmail = model.Email.Trim();

            if (await _context.Users.AnyAsync(u => u.UserName == normalizedUserName))
            {
                ModelState.AddModelError(nameof(model.UserName), "Tên đăng nhập đã tồn tại.");
            }

            if (await _context.Users.AnyAsync(u => u.Email == normalizedEmail))
            {
                ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new ApplicationUser
            {
                FullName = model.FullName.Trim(),
                UserName = normalizedUserName,
                Email = normalizedEmail,
                PasswordHash = string.Empty,
                Role = "Customer",
                IsLocked = false
            };

            user.PasswordHash = PasswordHasher.HashPassword(user, model.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đăng ký thành công. Hãy đăng nhập để tiếp tục.";

            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var loginValue = model.UserNameOrEmail.Trim();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == loginValue || u.Email == loginValue);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Thông tin đăng nhập không chính xác.");
                return View(model);
            }

            var passwordCheck = VerifyPassword(user, model.Password);
            if (!passwordCheck.IsValid)
            {
                ModelState.AddModelError(string.Empty, "Thông tin đăng nhập không chính xác.");
                return View(model);
            }

            if (passwordCheck.NeedsRehash)
            {
                user.PasswordHash = PasswordHasher.HashPassword(user, model.Password);
                await _context.SaveChangesAsync();
            }

            if (user.IsLocked)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản của bạn hiện đang bị khóa.");
                return View(model);
            }

            await SignInAsync(user, model.RememberMe);
            TempData["SuccessMessage"] = $"Xin chào {user.FullName}!";

            return LocalRedirect(returnUrl ?? Url.Action("Index", "Home")!);
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var input = model.UserNameOrEmail.Trim();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == input || u.Email == input);

            string? resetLink = null;
            string? resetPath = null;

            if (user != null)
            {
                var token = GenerateResetPasswordToken();
                var cacheEntryOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(ResetPasswordTokenMinutes)
                };

                await _cache.SetStringAsync(BuildResetPasswordCacheKey(token), user.Id.ToString(), cacheEntryOptions);

                resetPath = Url.Action(nameof(ResetPassword), "Account", new { token })
                    ?? $"/Account/ResetPassword?token={Uri.EscapeDataString(token)}";

                resetLink = string.IsNullOrWhiteSpace(Request.Host.Value)
                    ? resetPath
                    : $"{Request.Scheme}://{Request.Host}{resetPath}";
            }

            return View(
                "ForgotPasswordConfirmation",
                new ForgotPasswordConfirmationViewModel
                {
                    ResetLink = resetLink,
                    ResetPath = resetPath,
                    ExpiresInMinutes = ResetPasswordTokenMinutes
                });
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || await _cache.GetStringAsync(BuildResetPasswordCacheKey(token)) == null)
            {
                TempData["ErrorMessage"] = "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View(new ResetPasswordViewModel
            {
                Token = token
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var cacheKey = BuildResetPasswordCacheKey(model.Token);
            var userIdValue = await _cache.GetStringAsync(cacheKey);
            if (string.IsNullOrWhiteSpace(userIdValue) || !int.TryParse(userIdValue, out var userId))
            {
                ModelState.AddModelError(string.Empty, "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
                return View(model);
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Không tìm thấy tài khoản cần đặt lại mật khẩu.");
                return View(model);
            }

            user.PasswordHash = PasswordHasher.HashPassword(user, model.NewPassword);
            await _context.SaveChangesAsync();
            await _cache.RemoveAsync(cacheKey);

            TempData["SuccessMessage"] = "Đặt lại mật khẩu thành công. Hãy đăng nhập bằng mật khẩu mới.";
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = User.GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            var user = await _context.Users.FindAsync(userId.Value);
            if (user == null)
            {
                return NotFound();
            }

            var passwordCheck = VerifyPassword(user, model.CurrentPassword);
            if (!passwordCheck.IsValid)
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), "Mật khẩu hiện tại không đúng.");
                return View(model);
            }

            user.PasswordHash = PasswordHasher.HashPassword(user, model.NewPassword);
            await _context.SaveChangesAsync();

            await SignInAsync(user, false);
            TempData["SuccessMessage"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["SuccessMessage"] = "Bạn đã đăng xuất.";
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        private static string GenerateResetPasswordToken()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        }

        private static string BuildResetPasswordCacheKey(string token)
        {
            return $"{ResetPasswordCacheKeyPrefix}{token}";
        }

        private static PasswordCheckResult VerifyPassword(ApplicationUser user, string providedPassword)
        {
            try
            {
                var result = PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, providedPassword);
                return result switch
                {
                    PasswordVerificationResult.Success => new PasswordCheckResult(true, false),
                    PasswordVerificationResult.SuccessRehashNeeded => new PasswordCheckResult(true, true),
                    _ => user.PasswordHash == providedPassword
                        ? new PasswordCheckResult(true, true)
                        : new PasswordCheckResult(false, false)
                };
            }
            catch (FormatException)
            {
                return user.PasswordHash == providedPassword
                    ? new PasswordCheckResult(true, true)
                    : new PasswordCheckResult(false, false);
            }
        }

        private async Task SignInAsync(ApplicationUser user, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role),
                new("UserName", user.UserName)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var properties = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        }

        private readonly record struct PasswordCheckResult(bool IsValid, bool NeedsRehash);
    }
}
