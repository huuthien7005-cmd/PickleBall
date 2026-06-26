using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Services.Caching;
using WebApplication1.ViewModels;

namespace WebApplication1.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class ProductDetailsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ICacheService _cache;

        public ProductDetailsController(ApplicationDbContext context, ICacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        // GET: /product/{slug}
        [HttpGet]
        public async Task<IActionResult> Index(string slug)
        {
            if (string.IsNullOrEmpty(slug))
            {
                return NotFound();
            }

            // Get product by slug with related data
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Images.Where(i => !i.IsDeleted))
                .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);

            if (product == null)
            {
                return NotFound();
            }

            // Increment view count
            product.ViewCount++;
            await _context.SaveChangesAsync();

            // Get related products (10 items, IsFeatured prioritized, then by CreatedAt descending)
            // Note: This could also use CacheKeys if we add a RelatedProducts method to CacheKeys
            var relatedProducts = _cache.GetOrCreate($"{CacheKeys.ProductPrefix}Related:Category_{product.CategoryId}", () =>
            {
                return _context.Products
                    .Where(p => p.IsActive && p.CategoryId == product.CategoryId)
                    .OrderByDescending(p => p.IsFeatured)
                    .ThenByDescending(p => p.CreatedAt)
                    .Take(15) // Take more for filtering
                    .Select(p => new RelatedProductViewModel
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Slug = p.Slug,
                        Price = p.Price,
                        DiscountPrice = p.DiscountPrice,
                        MainImageUrl = p.Images
                            .Where(i => !i.IsDeleted)
                            .OrderBy(i => i.DisplayOrder)
                            .Select(i => i.ImageUrl)
                            .FirstOrDefault(),
                        IsFeatured = p.IsFeatured
                    })
                    .ToList();
            }, TimeSpan.FromMinutes(15));

            // Filter out current product and take 10
            relatedProducts = relatedProducts
                .Where(p => p.Id != product.Id)
                .Take(10)
                .ToList();

            // Map to ViewModel
            var viewModel = new ProductDetailViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Slug = product.Slug,
                Description = product.Description ?? string.Empty,
                Price = product.Price,
                DiscountPrice = product.DiscountPrice,
                Stock = product.Stock,
                Brand = product.Brand ?? string.Empty,
                Weight = product.Weight ?? string.Empty,
                GripSize = product.GripSize ?? string.Empty,
                Material = product.Material ?? string.Empty,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name ?? string.Empty,
                CategorySlug = product.Category?.Slug ?? string.Empty,
                IsActive = product.IsActive,
                IsFeatured = product.IsFeatured,
                ViewCount = product.ViewCount,
                ProductImages = product.Images
                    .Where(i => !i.IsDeleted)
                    .OrderBy(i => i.DisplayOrder)
                    .Select(i => new ProductImageViewModel
                    {
                        Id = i.Id,
                        ImageUrl = i.ImageUrl,
                        DisplayOrder = i.DisplayOrder,
                        IsPrimary = i.IsPrimary,
                        AltText = i.AltText ?? string.Empty
                    })
                    .ToList(),
                RelatedProducts = relatedProducts
            };

            return View(viewModel);
        }
    }
}
