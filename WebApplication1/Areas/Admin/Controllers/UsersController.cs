using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Areas.Admin.ViewModels;
using WebApplication1.Data;
using WebApplication1.Helpers.Filters;
using WebApplication1.Models.Entities;

namespace WebApplication1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AdminAuthorization]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public UsersController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Admin/Users (CHỈ CUSTOMER)
        public async Task<IActionResult> Index(int page = 1, string search = "")
        {
            const int pageSize = 10;

            // Chỉ lấy users có role Customer
            var customerRoleId = await _context.Roles
                .Where(r => r.Name == "Customer")
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            var query = from u in _context.Users
                        join ur in _context.UserRoles on u.Id equals ur.UserId
                        where ur.RoleId == customerRoleId
                        select u;

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u => u.Email.Contains(search) || (u.FullName != null && u.FullName.Contains(search)));
            }

            var totalUsers = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalUsers / pageSize);

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var userViewModels = new List<UserViewModel>();

            foreach (var user in users)
            {
                userViewModels.Add(new UserViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.FullName ?? string.Empty,
                    PhoneNumber = user.PhoneNumber ?? string.Empty,
                    Role = "Customer",
                    IsBlocked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt
                });
            }

            var viewModel = new UserListViewModel
            {
                Users = userViewModels,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalUsers,
                PageSize = pageSize,
                SearchTerm = search
            };

            return View(viewModel);
        }

        // GET: Admin/Users/Administrators (ADMIN & STAFF)
        public async Task<IActionResult> Administrators(int page = 1, string search = "")
        {
            const int pageSize = 10;

            // Chỉ lấy users có role Admin hoặc Staff
            var adminStaffRoleIds = await _context.Roles
                .Where(r => r.Name == "Admin" || r.Name == "Staff")
                .Select(r => r.Id)
                .ToListAsync();

            var query = from u in _context.Users
                        join ur in _context.UserRoles on u.Id equals ur.UserId
                        where adminStaffRoleIds.Contains(ur.RoleId)
                        select u;

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u => u.Email.Contains(search) || (u.FullName != null && u.FullName.Contains(search)));
            }

            var totalUsers = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalUsers / pageSize);

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var userViewModels = new List<UserViewModel>();

            foreach (var user in users)
            {
                // Get user roles from database
                var userRoles = await (from ur in _context.UserRoles
                                       join r in _context.Roles on ur.RoleId equals r.Id
                                       where ur.UserId == user.Id
                                       select r.Name).ToListAsync();

                var userRole = userRoles.FirstOrDefault() ?? "Customer";

                userViewModels.Add(new UserViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.FullName ?? string.Empty,
                    PhoneNumber = user.PhoneNumber ?? string.Empty,
                    Role = userRole,
                    IsBlocked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt
                });
            }

            var viewModel = new UserListViewModel
            {
                Users = userViewModels,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalUsers,
                PageSize = pageSize,
                SearchTerm = search
            };

            return View(viewModel);
        }

        // GET: Admin/Users/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _context.Users.FindAsync(id.ToString());
            if (user == null)
            {
                return NotFound();
            }

            // Get user roles from database
            var userRoles = await (from ur in _context.UserRoles
                                   join r in _context.Roles on ur.RoleId equals r.Id
                                   where ur.UserId == user.Id
                                   select r.Name).ToListAsync();

            var userRole = userRoles.FirstOrDefault() ?? "Customer";

            var userViewModel = new UserViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                Role = userRole,
                IsBlocked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            };

            return View(userViewModel);
        }

        // GET: Admin/Users/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/Users/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserViewModel userViewModel)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return Json(new { success = false, message = "Vui lòng kiểm tra lại thông tin", errors });
            }

            // Check if email already exists
            var existingUser = await _userManager.FindByEmailAsync(userViewModel.Email);
            if (existingUser != null)
            {
                return Json(new { success = false, message = "Email đã tồn tại trong hệ thống" });
            }

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                Email = userViewModel.Email,
                FullName = userViewModel.FullName,
                PhoneNumber = string.IsNullOrWhiteSpace(userViewModel.PhoneNumber) ? null : userViewModel.PhoneNumber,
                CreatedAt = DateTime.Now,
                EmailConfirmed = true,
                UserName = userViewModel.Email,
                LockoutEnabled = true
            };

            // Set lockout if IsBlocked is true
            if (userViewModel.IsBlocked)
            {
                user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
            }

            var result = await _userManager.CreateAsync(user, "123123");

            if (result.Succeeded)
            {
                // Add user to role
                var roleResult = await _userManager.AddToRoleAsync(user, userViewModel.Role);
                if (!roleResult.Succeeded)
                {
                    // If adding role failed, delete the user and show error
                    await _userManager.DeleteAsync(user);
                    var roleErrors = roleResult.Errors.Select(e => e.Description).ToList();
                    return Json(new { success = false, message = "Không thể gán vai trò cho người dùng", errors = roleErrors });
                }

                return Json(new { success = true, message = "Tạo người dùng thành công!" });
            }

            var createErrors = result.Errors.Select(e => e.Description).ToList();
            return Json(new { success = false, message = "Không thể tạo người dùng", errors = createErrors });
        }


        // GET: Admin/Users/Edit/5
        public async Task<IActionResult> Edit(string? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            // Get user roles from database
            var userRoles = await (from ur in _context.UserRoles
                                   join r in _context.Roles on ur.RoleId equals r.Id
                                   where ur.UserId == user.Id
                                   select r.Name).ToListAsync();

            var userRole = userRoles.FirstOrDefault() ?? "Customer";

            var userViewModel = new UserViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                Role = userRole,
                IsBlocked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            };

            return View(userViewModel);
        }

        // POST: Admin/Users/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, UserViewModel userViewModel)
        {
            if (id != userViewModel.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var user = await _context.Users.FindAsync(id.ToString());
                    if (user == null)
                    {
                        return NotFound();
                    }

                    user.Email = userViewModel.Email;
                    user.FullName = userViewModel.FullName;
                    user.PhoneNumber = userViewModel.PhoneNumber;
                    user.UserName = userViewModel.Email;

                    _context.Update(user);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await UserExists(userViewModel.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(userViewModel);
        }

        // POST: Admin/Users/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var user = await _context.Users.FindAsync(id.ToString());
            if (user != null)
            {
                //_context.Users.Remove(user);
                user.IsDeleted = true;
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không tìm thấy người dùng" });
        }

        // POST: Admin/Users/ToggleLockout/5
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ToggleLockout(string id, bool isLocked)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy người dùng" });
                }

                // Khóa: năm 2099, Mở khóa: năm 2000
                user.LockoutEnd = isLocked
                    ? new DateTimeOffset(new DateTime(2099, 12, 31), TimeSpan.Zero)
                    : new DateTimeOffset(new DateTime(2000, 1, 1), TimeSpan.Zero);

                user.AccessFailedCount = isLocked ? 5 : 0;

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = isLocked ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        private async Task<bool> UserExists(string id)
        {
            return await _context.Users.AnyAsync(e => e.Id == id.ToString());
        }
    }
}