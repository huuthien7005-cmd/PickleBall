using WebApplication1.Models.Entities;

namespace WebApplication1.Services.Caching
{
    /// <summary>
    /// Service responsible for smart cache invalidation
    /// Ensures only relevant caches are cleared when data changes
    /// </summary>
    public interface ICacheInvalidationService
    {
        /// <summary>
        /// Invalidate all caches related to a product (when created, updated, or deleted)
        /// </summary>
        void InvalidateProduct(Product product);

        /// <summary>
        /// Invalidate all caches related to a category (when created, updated, or deleted)
        /// </summary>
        void InvalidateCategory(Category category);

        /// <summary>
        /// Invalidate all caches related to an order (when created, updated, or deleted)
        /// </summary>
        void InvalidateOrder(Order order);

        /// <summary>
        /// Invalidate search caches (typically after product changes)
        /// </summary>
        void InvalidateSearch();

        /// <summary>
        /// Invalidate homepage caches (after featured product changes)
        /// </summary>
        void InvalidateHomepage();

        /// <summary>
        /// Invalidate dashboard caches (after order or product changes)
        /// </summary>
        void InvalidateDashboard();

        /// <summary>
        /// Invalidate all product-related caches (use sparingly, for bulk operations)
        /// </summary>
        void InvalidateAllProducts();

        /// <summary>
        /// Invalidate all category-related caches (use sparingly, for bulk operations)
        /// </summary>
        void InvalidateAllCategories();
    }
}
