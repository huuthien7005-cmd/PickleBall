using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;

namespace WebApplication1.Services.Caching
{
    /// <summary>
    /// In-memory cache service implementation
    /// Tracks all cache keys for efficient prefix-based removal
    /// </summary>
    public class MemoryCacheService : ICacheService
    {
        private readonly IMemoryCache _cache;
        private readonly ConcurrentDictionary<string, byte> _keys = new();
        private readonly SemaphoreSlim _lock = new(1, 1);

        public MemoryCacheService(IMemoryCache cache)
        {
            _cache = cache;
        }

        public T GetOrCreate<T>(string key, Func<T> factory, TimeSpan? expiration = null)
        {
            if (_cache.TryGetValue(key, out T cachedValue))
            {
                return cachedValue;
            }

            return _cache.GetOrCreate(key, entry =>
            {
                ConfigureCacheEntry(entry, key, expiration);
                return factory();
            })!;
        }

        public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null)
        {
            if (_cache.TryGetValue(key, out T cachedValue))
            {
                return cachedValue;
            }

            return (await _cache.GetOrCreateAsync(key, async entry =>
            {
                ConfigureCacheEntry(entry, key, expiration);
                return await factory();
            }))!;
        }

        public bool TryGetValue<T>(string key, out T value)
        {
            return _cache.TryGetValue(key, out value!);
        }

        public void Set<T>(string key, T value, TimeSpan? expiration = null)
        {
            var cacheEntryOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(30)
            };

            cacheEntryOptions.RegisterPostEvictionCallback((k, v, r, s) =>
            {
                _keys.TryRemove(k.ToString()!, out _);
            });

            _cache.Set(key, value, cacheEntryOptions);
            _keys.TryAdd(key, 0);
        }

        public void Remove(string key)
        {
            _cache.Remove(key);
            _keys.TryRemove(key, out _);
        }

        public void RemoveByPrefix(string prefix)
        {
            var keysToRemove = _keys.Keys.Where(k => k.StartsWith(prefix)).ToList();
            foreach (var key in keysToRemove)
            {
                Remove(key);
            }
        }

        public void Clear()
        {
            var allKeys = _keys.Keys.ToList();
            foreach (var key in allKeys)
            {
                Remove(key);
            }
        }

        private void ConfigureCacheEntry(ICacheEntry entry, string key, TimeSpan? expiration)
        {
            entry.AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(30);
            entry.RegisterPostEvictionCallback((k, v, r, s) =>
            {
                _keys.TryRemove(k.ToString()!, out _);
            });
            _keys.TryAdd(key, 0);
        }
    }
}
