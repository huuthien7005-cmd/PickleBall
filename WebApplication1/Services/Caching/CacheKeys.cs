namespace WebApplication1.Services.Caching
{
    /// <summary>
    /// Centralized cache key management for the entire application
    /// All cache keys should be defined here to avoid magic strings and ensure consistency
    /// </summary>
    public static class CacheKeys
    {
        // ==================== PRODUCT CACHE KEYS ====================

        /// <summary>
        /// Cache key for a single product by ID
        /// Pattern: "Product:Id:{productId}"
        /// </summary>
        public static string ProductById(int productId) => $"Product:Id:{productId}";

        /// <summary>
        /// Cache key for a single product by slug
        /// Pattern: "Product:Slug:{slug}"
        /// </summary>
        public static string ProductBySlug(string slug) => $"Product:Slug:{slug}";

        /// <summary>
        /// Cache key for products list with filters
        /// Pattern: "Products:List:Category_{categorySlug}_Sort_{sort}_Featured_{isFeatured}_Search_{search}"
        /// </summary>
        public static string ProductsList(string? categorySlug, string sort, bool isFeatured, string search)
        {
            var category = categorySlug ?? "all";
            var searchKey = string.IsNullOrWhiteSpace(search) ? "none" : search.ToLower().Trim();
            return $"Products:List:Category_{category}_Sort_{sort}_Featured_{isFeatured}_Search_{searchKey}";
        }

        /// <summary>
        /// Prefix for all product list caches
        /// </summary>
        public const string ProductsListPrefix = "Products:List:";

        /// <summary>
        /// Prefix for all product-related caches
        /// </summary>
        public const string ProductPrefix = "Product:";

        // ==================== CATEGORY CACHE KEYS ====================

        /// <summary>
        /// Cache key for a single category by ID
        /// Pattern: "Category:Id:{categoryId}"
        /// </summary>
        public static string CategoryById(int categoryId) => $"Category:Id:{categoryId}";

        /// <summary>
        /// Cache key for a single category by slug
        /// Pattern: "Category:Slug:{slug}"
        /// </summary>
        public static string CategoryBySlug(string slug) => $"Category:Slug:{slug}";

        /// <summary>
        /// Cache key for active categories menu
        /// </summary>
        public const string CategoriesActiveMenu = "Categories:Active:Menu";

        /// <summary>
        /// Cache key for category sidebar (with product counts)
        /// </summary>
        public const string CategoriesSidebar = "Categories:Sidebar";

        /// <summary>
        /// Prefix for all category-related caches
        /// </summary>
        public const string CategoryPrefix = "Category:";

        /// <summary>
        /// Prefix for all categories list caches
        /// </summary>
        public const string CategoriesPrefix = "Categories:";

        // ==================== HOMEPAGE CACHE KEYS ====================

        /// <summary>
        /// Cache key for featured products on homepage
        /// </summary>
        public const string HomepageFeaturedProducts = "Homepage:FeaturedProducts";

        /// <summary>
        /// Cache key for other (non-featured) products on homepage
        /// </summary>
        public const string HomepageOtherProducts = "Homepage:OtherProducts";

        /// <summary>
        /// Prefix for all homepage-related caches
        /// </summary>
        public const string HomepagePrefix = "Homepage:";

        // ==================== SEARCH CACHE KEYS ====================

        /// <summary>
        /// Cache key for search results
        /// Pattern: "Search:{query}"
        /// </summary>
        public static string SearchResults(string query) => $"Search:{query.ToLower().Trim()}";

        /// <summary>
        /// Prefix for all search-related caches
        /// </summary>
        public const string SearchPrefix = "Search:";

        // ==================== DASHBOARD CACHE KEYS ====================

        /// <summary>
        /// Cache key for dashboard statistics
        /// </summary>
        public const string DashboardStats = "Dashboard:Stats";

        /// <summary>
        /// Cache key for recent orders on dashboard
        /// </summary>
        public const string DashboardRecentOrders = "Dashboard:RecentOrders";

        /// <summary>
        /// Cache key for top selling products
        /// </summary>
        public const string DashboardTopProducts = "Dashboard:TopProducts";

        /// <summary>
        /// Prefix for all dashboard-related caches
        /// </summary>
        public const string DashboardPrefix = "Dashboard:";

        // ==================== ORDER CACHE KEYS ====================

        /// <summary>
        /// Cache key for a single order by ID
        /// Pattern: "Order:Id:{orderId}"
        /// </summary>
        public static string OrderById(int orderId) => $"Order:Id:{orderId}";

        /// <summary>
        /// Cache key for user's orders
        /// Pattern: "Orders:User:{userId}"
        /// </summary>
        public static string OrdersByUser(string userId) => $"Orders:User:{userId}";

        /// <summary>
        /// Prefix for all order-related caches
        /// </summary>
        public const string OrderPrefix = "Order:";

        // ==================== CART CACHE KEYS ====================

        /// <summary>
        /// Cache key for user's cart
        /// Pattern: "Cart:User:{userId}"
        /// </summary>
        public static string CartByUser(string userId) => $"Cart:User:{userId}";

        /// <summary>
        /// Prefix for all cart-related caches
        /// </summary>
        public const string CartPrefix = "Cart:";

        // ==================== BANNER CACHE KEYS ====================

        /// <summary>
        /// Cache key for active banners on homepage
        /// </summary>
        public const string HomepageBanners = "Homepage:Banners";

        /// <summary>
        /// Prefix for all banner-related caches
        /// </summary>
        public const string BannerPrefix = "Banner:";
    }
}
