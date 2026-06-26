using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Services.Caching;
using WebApplication1.ViewModels;

namespace WebApplication1.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ICacheService _cache;

        public ProductsController(ApplicationDbContext context, ICacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<IActionResult> Index(string? categorySlug, string? sort, bool? featured, string? search)
        {
            string categoryName = "Tất Cả Sản Phẩm";
            int? categoryId = null;

            // Filter by category if specified
            if (!string.IsNullOrEmpty(categorySlug))
            {
                var category = _cache.GetOrCreate(CacheKeys.CategoryBySlug(categorySlug), () =>
                {
                    return _context.Categories
                        .Where(c => c.Slug == categorySlug && c.IsActive)
                        .Select(c => new { c.Id, c.Name })
                        .FirstOrDefault();
                }, TimeSpan.FromHours(1));

                if (category != null)
                {
                    categoryId = category.Id;
                    categoryName = category.Name;
                }
            }

            // Update category name if searching
            if (!string.IsNullOrWhiteSpace(search))
            {
                categoryName = $"Kết quả tìm kiếm: \"{search}\"";
            }

            // Cache key based on category, sort, featured filter, and search
            var sortKey = sort ?? "newest";
            var isFeatured = featured ?? false;

            var products = _cache.GetOrCreate(CacheKeys.ProductsList(categorySlug, sortKey, isFeatured, search ?? string.Empty), () =>
            {
                var query = _context.Products
                    .Include(p => p.Category)
                    .Include(p => p.Images)
                    .Where(p => p.IsActive)
                    .AsQueryable();

                if (categoryId.HasValue)
                {
                    query = query.Where(p => p.CategoryId == categoryId.Value);
                }

                // Filter by featured products if specified
                if (isFeatured)
                {
                    query = query.Where(p => p.IsFeatured);
                }

                // Filter by search keyword if specified
                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(p => p.Name.Contains(search) || p.Description.Contains(search));
                }

                // Apply sorting
                query = sortKey switch
                {
                    "nameAsc" => query.OrderBy(p => p.Name),
                    "nameDesc" => query.OrderByDescending(p => p.Name),
                    "priceAsc" => query.OrderBy(p => p.DiscountPrice ?? p.Price),
                    "priceDesc" => query.OrderByDescending(p => p.DiscountPrice ?? p.Price),
                    "newest" => query.OrderByDescending(p => p.CreatedAt),
                    _ => query.OrderByDescending(p => p.CreatedAt)
                };

                return query.ToList();
            }, TimeSpan.FromMinutes(10));

            var viewModel = new ProductListViewModel
            {
                Products = products,
                CategoryName = categoryName,
                CurrentCategorySlug = categorySlug,
                CurrentSort = sortKey,
                IsFeaturedFilter = isFeatured,
                SearchKeyword = search
            };

            return View(viewModel);
        }
    }
}
