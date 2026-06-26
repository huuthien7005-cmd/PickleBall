using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
    public class ProductsController : Controller
    {
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ApplicationDbContext _context;
        private readonly ICacheInvalidationService _cacheInvalidation;

        public ProductsController(ApplicationDbContext context, ICloudinaryService cloudinaryService, ICacheInvalidationService cacheInvalidation)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
            _cacheInvalidation = cacheInvalidation;
        }

        // GET: Admin/Products
        public async Task<IActionResult> Index(int page = 1)
        {
            const int pageSize = 10;
            var totalProducts = await _context.Products.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);

            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Images.Where(i => !i.IsDeleted))
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var productViewModels = products.Select(p => new ProductViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Slug = p.Slug,
                Description = p.Description,
                Price = p.Price,
                DiscountPrice = p.DiscountPrice,
                Stock = p.Stock,
                Brand = p.Brand,
                Weight = p.Weight,
                GripSize = p.GripSize,
                Material = p.Material,
                CategoryId = p.CategoryId,
                CategoryName = p.Category?.Name ?? string.Empty,
                IsActive = p.IsActive,
                IsFeatured = p.IsFeatured,
                ViewCount = p.ViewCount,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                MainImageUrl = p.Images?.Where(i => !i.IsDeleted).OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl
            }).ToList();

            var viewModel = new ProductListViewModel
            {
                Products = productViewModels,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalProducts,
                PageSize = pageSize
            };

            return View(viewModel);
        }

        // GET: Admin/Products/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Images)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            var viewModel = new ProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Slug = product.Slug,
                Description = product.Description,
                Price = product.Price,
                DiscountPrice = product.DiscountPrice,
                Stock = product.Stock,
                Brand = product.Brand,
                Weight = product.Weight,
                GripSize = product.GripSize,
                Material = product.Material,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name ?? string.Empty,
                IsActive = product.IsActive,
                IsFeatured = product.IsFeatured,
                ViewCount = product.ViewCount,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt,
                MainImageUrl = product.Images?.FirstOrDefault()?.ImageUrl
            };

            return View(viewModel);
        }

        // GET: Admin/Products/Create
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name");
            return View();
        }

        // POST: Admin/Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel productViewModel)
        {
            try
            {
                var product = new Product
                {
                    Name = productViewModel.Name,
                    Slug = productViewModel.Slug,
                    Description = productViewModel.Description,
                    Price = productViewModel.Price,
                    DiscountPrice = productViewModel.DiscountPrice,
                    Stock = productViewModel.Stock,
                    Brand = productViewModel.Brand,
                    Weight = productViewModel.Weight,
                    GripSize = productViewModel.GripSize,
                    Material = productViewModel.Material,
                    CategoryId = productViewModel.CategoryId,
                    IsActive = productViewModel.IsActive,
                    IsFeatured = productViewModel.IsFeatured,
                    CreatedAt = DateTime.Now
                };

                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                // Upload images to Cloudinary and save to ProductImages
                if (productViewModel.NewImages != null && productViewModel.NewImages.Any())
                {
                    try
                    {
                        var imageUrls = await _cloudinaryService.UploadImagesAsync(productViewModel.NewImages, "products");

                        for (int i = 0; i < imageUrls.Count; i++)
                        {
                            var productImage = new ProductImage
                            {
                                ProductId = product.Id,
                                ImageUrl = imageUrls[i],
                                DisplayOrder = i,
                                IsPrimary = i == 0,
                                AltText = product.Name,
                                CreatedAt = DateTime.Now
                            };
                            _context.ProductImages.Add(productImage);
                        }
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        return Json(new { success = false, message = $"Lỗi khi upload ảnh: {ex.Message}" });
                    }
                }


                _cacheInvalidation.InvalidateProduct(product);

                return Json(new { success = true, message = "Sản phẩm đã được tạo thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        // GET: Admin/Products/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Images.Where(i => !i.IsDeleted))
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            var viewModel = new ProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Slug = product.Slug,
                Description = product.Description,
                Price = product.Price,
                DiscountPrice = product.DiscountPrice,
                Stock = product.Stock,
                Brand = product.Brand,
                Weight = product.Weight,
                GripSize = product.GripSize,
                Material = product.Material,
                CategoryId = product.CategoryId,
                IsActive = product.IsActive,
                IsFeatured = product.IsFeatured,
                ViewCount = product.ViewCount,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt,
                ProductImages = product.Images
                    .OrderBy(i => i.DisplayOrder)
                    .Select(i => new ProductImageViewModel
                    {
                        Id = i.Id,
                        ImageUrl = i.ImageUrl,
                        DisplayOrder = i.DisplayOrder,
                        IsPrimary = i.IsPrimary,
                        AltText = i.AltText,
                        IsDeleted = i.IsDeleted
                    }).ToList()
            };

            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name", product.CategoryId);
            return View(viewModel);
        }

        // POST: Admin/Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel productViewModel)
        {
            if (id != productViewModel.Id)
            {
                return Json(new { success = false, message = "ID không hợp lệ" });
            }

            try
            {
                var product = await _context.Products
                    .Include(p => p.Images)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (product == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm" });
                }

                product.Name = productViewModel.Name;
                product.Slug = productViewModel.Slug;
                product.Description = productViewModel.Description;
                product.Price = productViewModel.Price;
                product.DiscountPrice = productViewModel.DiscountPrice;
                product.Stock = productViewModel.Stock;
                product.Brand = productViewModel.Brand;
                product.Weight = productViewModel.Weight;
                product.GripSize = productViewModel.GripSize;
                product.Material = productViewModel.Material;
                product.CategoryId = productViewModel.CategoryId;
                product.IsActive = productViewModel.IsActive;
                product.IsFeatured = productViewModel.IsFeatured;
                product.UpdatedAt = DateTime.Now;

                // Handle image deletions (soft delete)
                if (productViewModel.ImagesToDelete != null && productViewModel.ImagesToDelete.Any())
                {
                    var imagesToDelete = product.Images.Where(i => productViewModel.ImagesToDelete.Contains(i.Id));
                    foreach (var image in imagesToDelete)
                    {
                        image.IsDeleted = true;
                        image.UpdatedAt = DateTime.Now;
                    }
                }

                // Upload new images to Cloudinary
                if (productViewModel.NewImages != null && productViewModel.NewImages.Any())
                {
                    try
                    {
                        var imageUrls = await _cloudinaryService.UploadImagesAsync(productViewModel.NewImages, "products");

                        var maxDisplayOrder = product.Images.Where(i => !i.IsDeleted).Any()
                            ? product.Images.Where(i => !i.IsDeleted).Max(i => i.DisplayOrder)
                            : -1;

                        for (int i = 0; i < imageUrls.Count; i++)
                        {
                            var productImage = new ProductImage
                            {
                                ProductId = product.Id,
                                ImageUrl = imageUrls[i],
                                DisplayOrder = maxDisplayOrder + i + 1,
                                IsPrimary = false,
                                AltText = product.Name,
                                CreatedAt = DateTime.Now
                            };
                            _context.ProductImages.Add(productImage);
                        }
                    }
                    catch (Exception ex)
                    {
                        return Json(new { success = false, message = $"Lỗi khi upload ảnh: {ex.Message}" });
                    }
                }

                _context.Update(product);
                await _context.SaveChangesAsync();


                _cacheInvalidation.InvalidateProduct(product);

                return Json(new { success = true, message = "Sản phẩm đã được cập nhật thành công!" });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(productViewModel.Id))
                {
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm" });
                }
                else
                {
                    return Json(new { success = false, message = "Lỗi cập nhật dữ liệu" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                product.IsDeleted = true;
                await _context.SaveChangesAsync();


                _cacheInvalidation.InvalidateProduct(product);

                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không tìm thấy sản phẩm" });
        }

        // POST: Admin/Products/ToggleFlashSale/5
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ToggleFlashSale(int id, bool isFlashSale)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm" });
                }

                product.IsFeatured = isFlashSale;
                product.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();

                // Smart cache invalidation - product became featured/unfeatured, invalidate homepage
                _cacheInvalidation.InvalidateProduct(product);

                return Json(new { success = true, message = "Cập nhật trạng thái xu hướng thành công" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}
