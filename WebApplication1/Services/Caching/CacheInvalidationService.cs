using WebApplication1.Models.Entities;

namespace WebApplication1.Services.Caching
{
    /// <summary>
    /// Smart cache invalidation service that only clears relevant caches
    /// Prevents unnecessary cache misses and improves performance
    /// </summary>
    public class CacheInvalidationService : ICacheInvalidationService
    {
        private readonly ICacheService _cache;

        public CacheInvalidationService(ICacheService cache)
        {
            _cache = cache;
        }

        /// <summary>
        /// Invalidate all caches related to a specific product
        /// This is called when a product is created, updated, or deleted
        /// </summary>
        public void InvalidateProduct(Product product)
        {
            // 1. Remove specific product caches
            _cache.Remove(CacheKeys.ProductById(product.Id));
            _cache.Remove(CacheKeys.ProductBySlug(product.Slug));

            // 2. Remove product lists that might contain this product
            // This removes all product lists (with different filters)
            _cache.RemoveByPrefix(CacheKeys.ProductsListPrefix);

            // 3. If product is featured, invalidate homepage
            if (product.IsFeatured)
            {
                InvalidateHomepage();
            }

            // 4. Invalidate search results (product might appear in searches)
            InvalidateSearch();
        }

        /// <summary>
        /// Invalidate all caches related to a specific category
        /// This is called when a category is created, updated, or deleted
        /// </summary>
        public void InvalidateCategory(Category category)
        {
            // 1. Remove specific category caches
            _cache.Remove(CacheKeys.CategoryById(category.Id));
            _cache.Remove(CacheKeys.CategoryBySlug(category.Slug));

            // 2. Remove category menu and sidebar
            _cache.Remove(CacheKeys.CategoriesActiveMenu);
            _cache.Remove(CacheKeys.CategoriesSidebar);

            // 3. Remove product lists (they display category names)
            _cache.RemoveByPrefix(CacheKeys.ProductsListPrefix);
        }

        /// <summary>
        /// Invalidate all caches related to a specific order
        /// This is called when an order is created, updated, or status changes
        /// </summary>
        public void InvalidateOrder(Order order)
        {
            // 1. Remove specific order cache
            _cache.Remove(CacheKeys.OrderById(order.Id));

            // 2. Remove user's order list
            _cache.Remove(CacheKeys.OrdersByUser(order.UserId));

            // 3. Invalidate dashboard (for new orders, order stats)
            InvalidateDashboard();
        }

        /// <summary>
        /// Invalidate all search result caches
        /// Called after product changes that might affect search results
        /// </summary>
        public void InvalidateSearch()
        {
            _cache.RemoveByPrefix(CacheKeys.SearchPrefix);
        }

        /// <summary>
        /// Invalidate homepage caches
        /// Called when featured products or homepage content changes
        /// </summary>
        public void InvalidateHomepage()
        {
            _cache.Remove(CacheKeys.HomepageFeaturedProducts);
            _cache.Remove(CacheKeys.HomepageOtherProducts);
        }

        /// <summary>
        /// Invalidate dashboard statistics and data
        /// Called when orders or products change that affect dashboard metrics
        /// </summary>
        public void InvalidateDashboard()
        {
            _cache.Remove(CacheKeys.DashboardStats);
            _cache.Remove(CacheKeys.DashboardRecentOrders);
            _cache.Remove(CacheKeys.DashboardTopProducts);
        }

        /// <summary>
        /// Nuclear option: Invalidate ALL product-related caches
        /// Use this only for bulk operations (e.g., importing products, bulk updates)
        /// </summary>
        public void InvalidateAllProducts()
        {
            _cache.RemoveByPrefix(CacheKeys.ProductPrefix);
            _cache.RemoveByPrefix(CacheKeys.ProductsListPrefix);
            InvalidateHomepage();
            InvalidateSearch();
            InvalidateDashboard();
        }

        /// <summary>
        /// Nuclear option: Invalidate ALL category-related caches
        /// Use this only for bulk operations (e.g., category restructuring)
        /// </summary>
        public void InvalidateAllCategories()
        {
            _cache.RemoveByPrefix(CacheKeys.CategoryPrefix);
            _cache.RemoveByPrefix(CacheKeys.CategoriesPrefix);
            _cache.RemoveByPrefix(CacheKeys.ProductsListPrefix); // Products lists show category info
        }
    }
}
