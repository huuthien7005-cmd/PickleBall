using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VNPAY.NET;
using WebApplication1.Data;
using WebApplication1.Extensions;
using WebApplication1.Middleware;
using WebApplication1.Models;
using WebApplication1.Models.Entities;
using WebApplication1.Services.Caching;
using WebApplication1.Services.Implementations;
using WebApplication1.Services.Interfaces;

// using WebApplication1.Services.Interfaces;
// using WebApplication1.Services.Implementations;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // cầu hình db
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(
                connectionString,
                sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                });
        });

        builder.Services.AddDatabaseDeveloperPageExceptionFilter();

        // cài đặt identity
        builder.Services.AddIdentity<User, IdentityRole>(options =>
        {
            options.Password.RequireDigit = false; // ko yêu cầu số 
            options.Password.RequiredLength = 6; // mk tối thiểu 6 kí tự (test cho tiện)
            options.Password.RequireNonAlphanumeric = false; // ko yêu cầu kí tự đặc biệtt
            options.Password.RequireUppercase = false; // ko yêu cầu chữ viết hoa
            options.Password.RequireLowercase = false; // ko yêu cầu chữ viết thường

            // cài đặt khóa acc
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            // cài đặt người dùng
            options.User.RequireUniqueEmail = false;

            // cài đặt đăng nhập
            options.SignIn.RequireConfirmedEmail = false; // test cho tiện
            options.SignIn.RequireConfirmedAccount = false;
            options.ClaimsIdentity.RoleClaimType = "role";
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders()
        .AddDefaultUI();

        // cấu hình cookie
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.LoginPath = "/Identity/Account/Login";
            options.LogoutPath = "/Identity/Account/Logout";
            options.AccessDeniedPath = "/Identity/Account/AccessDenied";
            options.SlidingExpiration = true;

            //options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            //options.Cookie.SameSite = SameSiteMode.Strict;
        });

        // session
        builder.Services.AddDistributedMemoryCache();

        builder.Services.AddSession(options =>
        {
            options.IdleTimeout = TimeSpan.FromMinutes(30); // session chết khi afk 30p -> người dùng bị đăng xuat
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });

        // rate limit
        builder.Services.Configure<RateLimitOptions>(options =>
        {
            options.MaxRequests = 50;
            options.Window = TimeSpan.FromMinutes(1); // Trong 1 phút
        });

        // tối ưu tài nguyên web (cache)
        builder.Services.AddWebOptimizer(pipeline =>
        {
            // Bundle và minify CSS
            pipeline.AddCssBundle("/css/bundle.css",
                "css/site.css",
                "lib/bootstrap/dist/css/bootstrap.min.css"
            ).UseContentRoot();

            // Bundle và minify JavaScript
            pipeline.AddJavaScriptBundle("/js/bundle.js",
                "lib/jquery/dist/jquery.min.js",
                "lib/bootstrap/dist/js/bootstrap.bundle.min.js",
                "js/site.js"
            ).UseContentRoot();

            // Minify tất cả CSS và JS files riêng lẻ
            pipeline.MinifyCssFiles();
            pipeline.MinifyJsFiles();
        });

        // đăng ký service

        // Cấu hình các biến email từ appsettings.json
        builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));

        // 
        builder.Services.AddScoped<IEmailService, EmailService>();
        builder.Services.AddScoped<IEmailSender, EmailSender>();

        // builder.Services.AddScoped<IProductService, ProductService>();
        // builder.Services.AddScoped<ICategoryService, CategoryService>();
        // builder.Services.AddScoped<IOrderService, OrderService>();
        // builder.Services.AddScoped<ICartService, CartService>();
        // builder.Services.AddScoped<IPaymentService, PaymentService>();
        // builder.Services.AddScoped<ISmsService, SmsService>();
        // builder.Services.AddScoped<ITwoFactorService, TwoFactorService>();


        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<ICacheService, MemoryCacheService>();
        builder.Services.AddSingleton<ICacheInvalidationService, CacheInvalidationService>();



        builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

        // Register VNPAY service
        builder.Services.AddScoped<IVnpay, Vnpay>();










        builder.Services.AddHttpClient();

        builder.Services.AddResponseCaching();

        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });

        builder.Services.AddControllersWithViews(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        });


        builder.Services.AddRazorPages();

        var app = builder.Build();

        // seed dữ liệu vào db
        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            try
            {
                var context = services.GetRequiredService<ApplicationDbContext>();
                var userManager = services.GetRequiredService<UserManager<User>>();
                var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            }
            catch (Exception ex)
            {
                var logger = services.GetRequiredService<ILogger<Program>>();
                logger.LogError(ex, "lỗi seeding j j đó");
            }
        }






        // cấu hình khi test
        if (app.Environment.IsDevelopment())
        {
            app.UseMigrationsEndPoint();
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.Use(async (context, next) =>
        {
            context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
            context.Response.Headers.Append("X-Frame-Options", "DENY");
            context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
            context.Response.Headers.Append("Referrer-Policy", "no-referrer");
            await next();
        });

        // Use WebOptimizer để bundle và minify CSS/JS
        app.UseWebOptimizer();

        app.UseHttpsRedirection();

        // .NET 9 uses MapStaticAssets() instead of UseStaticFiles()
        app.MapStaticAssets();

        // Add Rate Limiting Middleware
        app.UseRateLimiting();

        app.UseRouting();

        app.UseResponseCaching();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseSession();


        // Admin Area Route
        app.MapControllerRoute(
            name: "admin",
            pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

        app.MapControllerRoute(
            name: "productDetail",
            pattern: "product/{slug}",
            defaults: new { area = "Customer", controller = "ProductDetails", action = "Index" });

        app.MapControllerRoute(
            name: "category",
            pattern: "category/{slug}",
            defaults: new { controller = "Products", action = "Index" });

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}",
            defaults: new { area = "Customer" })
            .WithStaticAssets();

        app.MapRazorPages()
           .WithStaticAssets();

        app.Run();
    }
}
