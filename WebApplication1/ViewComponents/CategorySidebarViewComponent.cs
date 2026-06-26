using Microsoft.AspNetCore.Mvc;
using WebApplication1.Data;
using WebApplication1.Services.Caching;

namespace WebApplication1.ViewComponents
{
    public class CategorySidebarViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        private readonly ICacheService _cache;

        public CategorySidebarViewComponent(ApplicationDbContext context, ICacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<IViewComponentResult> InvokeAsync(string? currentCategorySlug)
        {
            ViewBag.CurrentCategorySlug = currentCategorySlug;

            var categories = _cache.GetOrCreate(CacheKeys.CategoriesSidebar, () =>
            {
                return _context.Categories
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.DisplayOrder)
                    .ThenBy(c => c.Name)
                    .ToList();
            }, TimeSpan.FromHours(1));

            return View(categories);
        }
    }
}
