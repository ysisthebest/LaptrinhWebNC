using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using WebBanDoCongNghe.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetAttemptedValueIsInvalidAccessor((value, fieldName) => $"Giá trị '{value}' không hợp lệ cho trường {fieldName}.");
    messages.SetMissingBindRequiredValueAccessor(fieldName => $"Trường {fieldName} là bắt buộc.");
    messages.SetMissingKeyOrValueAccessor(() => "Vui lòng nhập đầy đủ thông tin.");
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "Nội dung gửi lên không hợp lệ.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Giá trị '{value}' không hợp lệ.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị nhập vào không hợp lệ.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị nhập vào phải là số.");
    messages.SetUnknownValueIsInvalidAccessor(fieldName => $"Giá trị của trường {fieldName} không hợp lệ.");
    messages.SetValueIsInvalidAccessor(value => $"Giá trị '{value}' không hợp lệ.");
    messages.SetValueMustBeANumberAccessor(fieldName => $"Trường {fieldName} phải là số.");
    messages.SetValueMustNotBeNullAccessor(fieldName => $"Trường {fieldName} là bắt buộc.");
});
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure()));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.HttpOnly = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(2);
});

var app = builder.Build();

var runMigrationsOnStartup = builder.Configuration.GetValue<bool>("DatabaseSettings:RunMigrationsOnStartup");
if (runMigrationsOnStartup)
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
