using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Areas.Admin.ViewModels;
using WebApplication1.Data;
using WebApplication1.Models.Entities;
using WebApplication1.Services.Caching;

namespace WebApplication1.Areas.Admin.Controllers
{
    [Area("Admin")]
    //[AdminAuthorization]
    [Authorize(Roles = "Admin,Staff")]
    public class DashboardController : Controller
    {
        private readonly ILogger<DashboardController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly ICacheService _cache;

        public DashboardController(
            ILogger<DashboardController> logger,
            ApplicationDbContext context,
            UserManager<User> userManager,
            ICacheService cache)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
            _cache = cache;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                _logger.LogInformation("Trang chủ Admin (TEST)(TÉT)");

                var stats = _cache.GetOrCreate(CacheKeys.DashboardStats, () =>
                {
                    return GetDashboardStatistics().GetAwaiter().GetResult();
                }, TimeSpan.FromMinutes(5));

                var recentOrders = _cache.GetOrCreate(CacheKeys.DashboardRecentOrders, () =>
                {
                    return GetRecentOrders();
                }, TimeSpan.FromMinutes(2));

                var monthlyRevenue = _cache.GetOrCreate($"{CacheKeys.DashboardPrefix}MonthlyRevenue_{DateTime.Now.Year}", () =>
                {
                    return GetMonthlyRevenueData().GetAwaiter().GetResult();
                }, TimeSpan.FromHours(1));

                var recentUsers = _cache.GetOrCreate($"{CacheKeys.DashboardPrefix}RecentUsers", () =>
                {
                    return GetRecentUsersData().GetAwaiter().GetResult();
                }, TimeSpan.FromMinutes(5));

                var dashboardViewModel = new DashboardViewModel
                {
                    TotalRevenue = stats.TotalRevenue,
                    TotalOrders = stats.TotalOrders,
                    TotalCustomers = stats.TotalCustomers,
                    TotalProducts = stats.TotalProducts,
                    RecentOrders = recentOrders,
                    MonthlyRevenue = monthlyRevenue,
                    RecentUsers = recentUsers
                };

                return View(dashboardViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard");
                TempData["Error"] = "Có lỗi xảy ra khi tải dashboard.";
                return View(new DashboardViewModel());
            }
        }

        // API endpoint for AJAX data refresh
        [HttpGet]
        public async Task<JsonResult> GetDashboardData()
        {
            try
            {
                var stats = await GetDashboardStatistics();

                var data = new
                {
                    totalRevenue = stats.TotalRevenue,
                    totalOrders = stats.TotalOrders,
                    totalCustomers = stats.TotalCustomers,
                    totalProducts = stats.TotalProducts,
                    recentOrders = GetRecentOrders().Take(5).ToList(),
                    chartData = await GetMonthlyRevenueData()
                };

                return Json(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting dashboard data");
                return Json(new { success = false, message = "Lỗi khi lấy dữ liệu" });
            }
        }

        // AJAX endpoint to refresh statistics
        [HttpPost]
        public async Task<JsonResult> RefreshStatistics()
        {
            try
            {
                var statistics = await GetDashboardStatistics();

                var stats = new
                {
                    totalRevenue = statistics.TotalRevenue,
                    totalOrders = statistics.TotalOrders,
                    totalCustomers = statistics.TotalCustomers,
                    totalProducts = statistics.TotalProducts
                };

                return Json(new { success = true, stats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing statistics");
                return Json(new { success = false, message = "Lỗi khi làm mới thống kê" });
            }
        }

        private List<RecentOrderViewModel> GetRecentOrders()
        {
            var recentOrders = _context.Orders
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .OrderByDescending(o => o.OrderDate)
                .Take(10)
                .ToList() // Execute query first
                .Select(o => new RecentOrderViewModel
                {
                    Id = o.OrderNumber,
                    CustomerName = o.CustomerName,
                    ProductName = o.OrderDetails.FirstOrDefault() != null ? o.OrderDetails.First().Product.Name : "N/A",
                    TotalAmount = o.Total,
                    Status = o.Status,
                    CreatedDate = o.OrderDate,
                    StatusBadgeClass = GetStatusBadgeClass(o.Status)
                })
                .ToList();

            return recentOrders;
        }

        private string GetStatusBadgeClass(string status)
        {
            return status switch
            {
                "Pending" => "bg-warning",
                "Success" => "bg-success",
                "Cancelled" => "bg-danger",
                _ => "bg-secondary"
            };
        }

        private async Task<(decimal TotalRevenue, int TotalOrders, int TotalCustomers, int TotalProducts)> GetDashboardStatistics()
        {
            var totalRevenue = await _context.Orders
                .Where(o => o.Status == "Success" && !o.IsDeleted)
                .SumAsync(o => (decimal?)o.Total) ?? 0;

            var totalOrders = await _context.Orders
                .Where(o => o.Status == "Success" && !o.IsDeleted)
                .CountAsync();

            //var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Customer");
            //var totalCustomers = 0;
            //if (customerRole != null)
            //{
            //    totalCustomers = await _context.UserRoles
            //        .Where(ur => ur.RoleId == customerRole.Id)
            //        .Join(_context.Users.Where(u => !u.IsDeleted),
            //              ur => ur.UserId,
            //              u => u.Id,
            //              (ur, u) => u)
            //        .CountAsync();
            //}


            // lấy ra ds người dùng có role = customer
            var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Customer");

            int totalCustomers = 0;
            if (customerRole != null)
            {
                totalCustomers = await (
                    from ur in _context.UserRoles
                    join u in _context.Users on ur.UserId equals u.Id
                    where ur.RoleId == customerRole.Id && !u.IsDeleted
                    select u.Id
                ).Distinct().CountAsync();
            }


            // Đếm số sản phẩm chưa bị xóa
            var totalProducts = await _context.Products
                .Where(p => !p.IsDeleted)
                .CountAsync();

            return (totalRevenue, totalOrders, totalCustomers, totalProducts);
        }

        private async Task<List<decimal>> GetMonthlyRevenueData()
        {
            var currentYear = DateTime.Now.Year;
            var monthlyRevenue = new List<decimal>();

            // Tính doanh thu cho 12 tháng trong năm hiện tại
            for (int month = 1; month <= 12; month++)
            {
                var revenue = await _context.Orders
                    .Where(o => o.Status == "Success" &&
                                !o.IsDeleted &&
                                o.OrderDate.Year == currentYear &&
                                o.OrderDate.Month == month)
                    .SumAsync(o => (decimal?)o.Total) ?? 0;

                monthlyRevenue.Add(revenue);
            }

            return monthlyRevenue;
        }

        private async Task<List<RecentUserViewModel>> GetRecentUsersData()
        {
            // Lấy 5 người dùng Customer mới nhất (chưa bị xóa)
            var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Customer");

            if (customerRole == null)
            {
                return new List<RecentUserViewModel>();
            }

            var recentUsers = await _context.UserRoles
                .Where(ur => ur.RoleId == customerRole.Id)
                .Join(_context.Users.Where(u => !u.IsDeleted),
                      ur => ur.UserId,
                      u => u.Id,
                      (ur, u) => u)
                .OrderByDescending(u => u.CreatedAt)
                .Take(5)
                .Select(u => new RecentUserViewModel
                {
                    Id = u.Id,
                    FullName = !string.IsNullOrEmpty(u.FullName) ? u.FullName : u.Email ?? "N/A",
                    Email = u.Email ?? "N/A",
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();

            return recentUsers;
        }

        // AJAX endpoint for waiting orders
        [HttpGet]
        public async Task<JsonResult> GetWaitingOrders()
        {
            try
            {
                var waitingOrders = await _context.Orders
                    .Where(o => o.Status == "Pending")
                    .Include(o => o.OrderDetails)
                        .ThenInclude(od => od.Product)
                    .OrderByDescending(o => o.OrderDate)
                    .Select(o => new
                    {
                        id = o.Id,
                        orderNumber = o.OrderNumber,
                        customerName = o.CustomerName,
                        customerEmail = o.CustomerEmail,
                        customerPhone = o.CustomerPhone,
                        total = o.Total,
                        createdAt = o.OrderDate,
                        status = o.Status,
                        items = o.OrderDetails.Select(od => new
                        {
                            name = od.Product.Name,
                            quantity = od.Quantity,
                            unitPrice = od.UnitPrice
                        }).ToList()
                    })
                    .ToListAsync();

                return Json(new { success = true, data = waitingOrders });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting waiting orders");
                return Json(new { success = false, error = "Lỗi khi lấy dữ liệu" });
            }
        }

        // AJAX endpoint for recent users
        [HttpGet]
        public async Task<JsonResult> GetRecentUsers()
        {
            try
            {
                // Lấy 5 người dùng Customer mới nhất (chưa bị xóa)
                var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Customer");

                if (customerRole == null)
                {
                    return Json(new List<object>());
                }

                var recentUsers = await _context.UserRoles
                    .Where(ur => ur.RoleId == customerRole.Id)
                    .Join(_context.Users.Where(u => !u.IsDeleted),
                          ur => ur.UserId,
                          u => u.Id,
                          (ur, u) => u)
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(5)
                    .Select(u => new
                    {
                        id = u.Id,
                        fullName = !string.IsNullOrEmpty(u.FullName) ? u.FullName : u.Email,
                        email = u.Email,
                        createdAt = u.CreatedAt
                    })
                    .ToListAsync();

                return Json(recentUsers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent users");
                return Json(new { error = "Lỗi khi lấy dữ liệu" });
            }
        }

        // AJAX endpoint for revenue chart data
        [HttpGet]
        public async Task<JsonResult> GetRevenueChartData(string month = "")
        {
            try
            {
                var monthlyRevenue = await GetMonthlyRevenueData();

                var data = new
                {
                    labels = new[] { "Tháng 1", "Tháng 2", "Tháng 3", "Tháng 4", "Tháng 5", "Tháng 6",
                                     "Tháng 7", "Tháng 8", "Tháng 9", "Tháng 10", "Tháng 11", "Tháng 12" },
                    values = monthlyRevenue,
                    months = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 }
                };

                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chart data");
                return Json(new { error = "Lỗi khi lấy dữ liệu" });
            }
        }


    }
}