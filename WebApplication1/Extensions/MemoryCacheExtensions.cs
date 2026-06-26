using Microsoft.Extensions.Caching.Memory;

namespace WebApplication1.Extensions
{
    public static class MemoryCacheExtensions
    {
        /// <summary>
        /// Get value from cache or create new if not exists
        /// </summary>
        public static TItem GetOrCreate<TItem>(this IMemoryCache cache, object key, Func<TItem> factory, MemoryCacheEntryOptions options = null)
        {
            if (!cache.TryGetValue(key, out TItem result))
            {
                result = factory();
                cache.Set(key, result, options);
            }
            return result;
        }

        /// <summary>
        /// Get value from cache or create new with expiration
        /// </summary>
        public static TItem GetOrCreate<TItem>(this IMemoryCache cache, object key, Func<TItem> factory, TimeSpan absoluteExpiration)
        {
            var cacheEntryOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = absoluteExpiration
            };

            return GetOrCreate(cache, key, factory, cacheEntryOptions);
        }
    }
}