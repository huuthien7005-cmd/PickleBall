using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Areas.Admin.ViewModels;
using WebApplication1.Data;
using WebApplication1.Models.Entities;
using WebApplication1.Services.Caching;
using WebApplication1.Services.Interfaces;

namespace WebApplication1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Staff")]
    public class BannersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ICacheService _cache;

        public BannersController(ApplicationDbContext context, ICloudinaryService cloudinaryService, ICacheService cache)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
            _cache = cache;
        }

        // GET: Admin/Banners
        public async Task<IActionResult> Index()
        {
            var banners = await _context.Banners
                .OrderBy(b => b.DisplayOrder)
                .ThenByDescending(b => b.CreatedAt)
                .ToListAsync();

            var viewModel = new BannerListViewModel
            {
                Banners = banners.Select(b => new BannerViewModel
                {
                    Id = b.Id,
                    ImageUrl = b.ImageUrl,
                    DisplayOrder = b.DisplayOrder,
                    IsActive = b.IsActive,
                    CreatedAt = b.CreatedAt,
                    UpdatedAt = b.UpdatedAt
                }).ToList()
            };

            return View(viewModel);
        }

        // GET: Admin/Banners/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/Banners/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BannerViewModel viewModel)
        {
            try
            {
                if (viewModel.NewImage == null)
                {
                    return Json(new { success = false, message = "Vui lòng chọn ảnh banner" });
                }

                // Upload image to Cloudinary
                string imageUrl;
                try
                {
                    var imageUrls = await _cloudinaryService.UploadImagesAsync(new List<IFormFile> { viewModel.NewImage }, "banners");
                    imageUrl = imageUrls.FirstOrDefault() ?? string.Empty;
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = $"Lỗi khi upload ảnh: {ex.Message}" });
                }

                var banner = new Banner
                {
                    ImageUrl = imageUrl,
                    DisplayOrder = viewModel.DisplayOrder,
                    IsActive = viewModel.IsActive,
                    CreatedAt = DateTime.Now
                };

                _context.Banners.Add(banner);
                await _context.SaveChangesAsync();

                // Invalidate banner cache
                _cache.RemoveByPrefix(CacheKeys.BannerPrefix);
                _cache.Remove(CacheKeys.HomepageBanners);

                return Json(new { success = true, message = "Banner đã được tạo thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        // GET: Admin/Banners/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var banner = await _context.Banners.FindAsync(id);
            if (banner == null)
            {
                return NotFound();
            }

            var viewModel = new BannerViewModel
            {
                Id = banner.Id,
                ImageUrl = banner.ImageUrl,
                DisplayOrder = banner.DisplayOrder,
                IsActive = banner.IsActive,
                CreatedAt = banner.CreatedAt,
                UpdatedAt = banner.UpdatedAt
            };

            return View(viewModel);
        }

        // POST: Admin/Banners/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BannerViewModel viewModel)
        {
            if (id != viewModel.Id)
            {
                return Json(new { success = false, message = "ID không hợp lệ" });
            }

            try
            {
                var banner = await _context.Banners.FindAsync(id);
                if (banner == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy banner" });
                }

                // Upload new image if provided
                if (viewModel.NewImage != null)
                {
                    try
                    {
                        var imageUrls = await _cloudinaryService.UploadImagesAsync(new List<IFormFile> { viewModel.NewImage }, "banners");
                        banner.ImageUrl = imageUrls.FirstOrDefault() ?? banner.ImageUrl;
                    }
                    catch (Exception ex)
                    {
                        return Json(new { success = false, message = $"Lỗi khi upload ảnh: {ex.Message}" });
                    }
                }

                banner.DisplayOrder = viewModel.DisplayOrder;
                banner.IsActive = viewModel.IsActive;
                banner.UpdatedAt = DateTime.Now;

                _context.Update(banner);
                await _context.SaveChangesAsync();

                // Invalidate banner cache
                _cache.RemoveByPrefix(CacheKeys.BannerPrefix);
                _cache.Remove(CacheKeys.HomepageBanners);

                return Json(new { success = true, message = "Banner đã được cập nhật thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        // POST: Admin/Banners/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var banner = await _context.Banners.FindAsync(id);
            if (banner != null)
            {
                banner.IsDeleted = true;
                banner.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();

                // Invalidate banner cache
                _cache.RemoveByPrefix(CacheKeys.BannerPrefix);
                _cache.Remove(CacheKeys.HomepageBanners);

                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không tìm thấy banner" });
        }

        // POST: Admin/Banners/ToggleActive/5
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ToggleActive(int id, bool isActive)
        {
            try
            {
                var banner = await _context.Banners.FindAsync(id);
                if (banner == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy banner" });
                }

                banner.IsActive = isActive;
                banner.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();

                // Invalidate banner cache
                _cache.RemoveByPrefix(CacheKeys.BannerPrefix);
                _cache.Remove(CacheKeys.HomepageBanners);

                return Json(new { success = true, message = "Cập nhật trạng thái thành công" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }
    }
}
