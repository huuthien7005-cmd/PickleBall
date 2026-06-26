using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Areas.Admin.ViewModels;
using WebApplication1.Data;
using WebApplication1.Models.Entities;
using WebApplication1.Services.Caching;

namespace WebApplication1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Staff")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ICacheInvalidationService _cacheInvalidation;

        public CategoriesController(ApplicationDbContext context, ICacheInvalidationService cacheInvalidation)
        {
            _context = context;
            _cacheInvalidation = cacheInvalidation;
        }

        // GET: Admin/Categories
        public async Task<IActionResult> Index()
        {
            // Load tất cả categories để hỗ trợ drag & drop tốt hơn
            // Nếu có quá nhiều categories (>100), có thể cân nhắc thêm phân trang
            var totalCategories = await _context.Categories.CountAsync();

            var categories = await _context.Categories
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();

            var categoryViewModels = categories.Select(c => new CategoryViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Description = c.Description,
                IsActive = c.IsActive,
                DisplayOrder = c.DisplayOrder,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                ProductCount = _context.Products.Count(p => p.CategoryId == c.Id),
                CreatedAtFormatted = c.CreatedAt.ToString("dd/MM/yyyy")
            }).ToList();

            var viewModel = new CategoryListViewModel
            {
                Categories = categoryViewModels,
                CurrentPage = 1,
                TotalPages = 1,
                TotalCount = totalCategories,
                PageSize = totalCategories
            };

            return View(viewModel);
        }

        // GET: Admin/Categories/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories
                .FirstOrDefaultAsync(m => m.Id == id);
            if (category == null)
            {
                return NotFound();
            }

            var viewModel = new CategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,
                IsActive = category.IsActive,
                DisplayOrder = category.DisplayOrder,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt,
                ProductCount = _context.Products.Count(p => p.CategoryId == category.Id),
                CreatedAtFormatted = category.CreatedAt.ToString("dd/MM/yyyy")
            };

            return View(viewModel);
        }

        // GET: Admin/Categories/Create
        public IActionResult Create()
        {
            var maxOrder = _context.Categories.Max(c => (int?)c.DisplayOrder) ?? 0;
            ViewBag.NextDisplayOrder = maxOrder + 1;
            return View();
        }

        // POST: Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryViewModel categoryViewModel)
        {
            if (ModelState.IsValid)
            {
                // Tự động lấy DisplayOrder = max + 1
                var maxOrder = await _context.Categories.MaxAsync(c => (int?)c.DisplayOrder) ?? 0;

                var category = new Category
                {
                    Name = categoryViewModel.Name,
                    Slug = categoryViewModel.Slug,
                    Description = categoryViewModel.Description,
                    IsActive = categoryViewModel.IsActive,
                    DisplayOrder = maxOrder + 1,
                    CreatedAt = DateTime.Now
                };

                _context.Categories.Add(category);
                await _context.SaveChangesAsync();

                _cacheInvalidation.InvalidateCategory(category);

                return RedirectToAction(nameof(Index));
            }
            return View(categoryViewModel);
        }

        // GET: Admin/Categories/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            var viewModel = new CategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,
                IsActive = category.IsActive,
                DisplayOrder = category.DisplayOrder,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt,
                ProductCount = _context.Products.Count(p => p.CategoryId == category.Id)
            };

            return View(viewModel);
        }

        // POST: Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CategoryViewModel categoryViewModel)
        {
            if (id != categoryViewModel.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var category = await _context.Categories.FindAsync(id);
                    if (category == null)
                    {
                        return NotFound();
                    }

                    category.Name = categoryViewModel.Name;
                    category.Slug = categoryViewModel.Slug;
                    category.Description = categoryViewModel.Description;
                    category.IsActive = categoryViewModel.IsActive;
                    // DisplayOrder sẽ chỉ thay đổi qua drag & drop, không cho edit thủ công
                    category.UpdatedAt = DateTime.Now;

                    _context.Update(category);
                    await _context.SaveChangesAsync();

                    _cacheInvalidation.InvalidateCategory(category);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CategoryExists(categoryViewModel.Id))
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
            return View(categoryViewModel);
        }

        // GET: Admin/Categories/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories
                .FirstOrDefaultAsync(m => m.Id == id);
            if (category == null)
            {
                return NotFound();
            }

            var viewModel = new CategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive,
                CreatedAt = category.CreatedAt,
                ProductCount = _context.Products.Count(p => p.CategoryId == category.Id)
            };

            return View(viewModel);
        }

        // POST: Admin/Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category != null)
            {
                category.IsDeleted = true;
                await _context.SaveChangesAsync();


                _cacheInvalidation.InvalidateCategory(category);

                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không tìm thấy danh mục" });
        }

        private bool CategoryExists(int id)
        {
            return _context.Categories.Any(e => e.Id == id);
        }

        // POST: Admin/Categories/Reorder
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Reorder([FromBody] List<int> categoryIds)
        {
            try
            {
                if (categoryIds == null || categoryIds.Count == 0)
                {
                    return Json(new { success = false, message = "Danh sách rỗng" });
                }

                // Renumber toàn bộ categories theo thứ tự mới
                for (int i = 0; i < categoryIds.Count; i++)
                {
                    var category = await _context.Categories.FindAsync(categoryIds[i]);
                    if (category != null)
                    {
                        category.DisplayOrder = i + 1;
                        category.UpdatedAt = DateTime.Now;
                    }
                }

                await _context.SaveChangesAsync();

                // Invalidate cache cho tất cả categories
                var allCategories = await _context.Categories.ToListAsync();
                foreach (var cat in allCategories)
                {
                    _cacheInvalidation.InvalidateCategory(cat);
                }

                return Json(new { success = true, message = "Đã cập nhật thứ tự thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        // POST: Admin/Categories/NormalizeOrder
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> NormalizeOrder()
        {
            try
            {
                // Lấy tất cả categories, sắp xếp theo DisplayOrder hiện tại, rồi renumber
                var categories = await _context.Categories
                    .OrderBy(c => c.DisplayOrder)
                    .ThenBy(c => c.Name)
                    .ToListAsync();

                for (int i = 0; i < categories.Count; i++)
                {
                    categories[i].DisplayOrder = i + 1;
                    categories[i].UpdatedAt = DateTime.Now;
                }

                await _context.SaveChangesAsync();

                // Invalidate cache cho tất cả categories
                foreach (var cat in categories)
                {
                    _cacheInvalidation.InvalidateCategory(cat);
                }

                return Json(new { success = true, message = "Đã chuẩn hóa thứ tự thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }
    }
}
