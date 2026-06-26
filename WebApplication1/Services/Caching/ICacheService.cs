namespace WebApplication1.Services.Caching
{
    /// <summary>
    /// Cache service interface for managing application caching
    /// </summary>
    public interface ICacheService
    {
        /// <summary>
        /// Get value from cache or create it using factory function if not exists
        /// </summary>
        T GetOrCreate<T>(string key, Func<T> factory, TimeSpan? expiration = null);

        /// <summary>
        /// Async version of GetOrCreate
        /// </summary>
        Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null);

        /// <summary>
        /// Try to get value from cache
        /// </summary>
        bool TryGetValue<T>(string key, out T value);

        /// <summary>
        /// Set value in cache with optional expiration
        /// </summary>
        void Set<T>(string key, T value, TimeSpan? expiration = null);

        /// <summary>
        /// Remove a specific cache entry
        /// </summary>
        void Remove(string key);

        /// <summary>
        /// Remove all cache entries with a specific prefix
        /// </summary>
        void RemoveByPrefix(string prefix);

        /// <summary>
        /// Clear all cache entries
        /// </summary>
        void Clear();
    }
}
