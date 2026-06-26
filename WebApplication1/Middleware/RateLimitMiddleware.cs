using Microsoft.Extensions.Caching.Memory;
using System.Net;

namespace WebApplication1.Middleware
{
    public class RateLimitOptions
    {
        public int MaxRequests { get; set; }
        public TimeSpan Window { get; set; }
        public string? Whitelist { get; set; }
    }

    public class RateLimitMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IMemoryCache _cache;
        private readonly ILogger<RateLimitMiddleware> _logger;
        private readonly RateLimitOptions _options;

        public RateLimitMiddleware(
            RequestDelegate next,
            IMemoryCache cache,
            ILogger<RateLimitMiddleware> logger,
            Microsoft.Extensions.Options.IOptions<RateLimitOptions> options)
        {
            _next = next;
            _cache = cache;
            _logger = logger;
            _options = options.Value;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Skip static files - không áp dụng rate limit cho static resources
            if (IsStaticFile(context))
            {
                await _next(context);
                return;
            }

            // Lấy IP address
            var clientIp = GetClientIpAddress(context);

            // Kiểm tra whitelist
            if (!string.IsNullOrEmpty(_options.Whitelist) && _options.Whitelist.Split(',').Contains(clientIp))
            {
                await _next(context);
                return;
            }

            // Tạo cache key theo IP và phút
            var currentMinute = DateTime.UtcNow.ToString("yyyyMMddHHmm");
            var cacheKey = $"rate_limit_{clientIp}_{currentMinute}";

            // Lấy số request hiện tại từ cache
            var requestCount = _cache.Get<int>(cacheKey);

            _logger.LogDebug($"IP {clientIp} has made {requestCount} requests");

            // Kiểm tra nếu vượt quá limit
            if (requestCount >= _options.MaxRequests)
            {
                _logger.LogWarning($"Rate limit exceeded for IP: {clientIp}");

                context.Response.StatusCode = (int)HttpStatusCode.TooManyRequests;
                context.Response.Headers.Add("Retry-After", _options.Window.TotalSeconds.ToString());
                context.Response.ContentType = "application/json";

                await context.Response.WriteAsync("{\"error\":\"Too Many Requests\",\"message\":\"Rate limit exceeded. Please try again later.\"}");
                return;
            }

            // Tăng số request và cache
            _cache.Set(cacheKey, requestCount + 1, _options.Window);

            await _next(context);
        }

        private bool IsStaticFile(HttpContext context)
        {
            var path = context.Request.Path.Value?.ToLower();
            if (string.IsNullOrEmpty(path))
                return false;

            // Check static file paths
            if (path.StartsWith("/css/") ||
                path.StartsWith("/js/") ||
                path.StartsWith("/lib/") ||
                path.StartsWith("/img/") ||
                path.StartsWith("/images/") ||
                path.StartsWith("/fonts/") ||
                path.StartsWith("/webfonts/"))
            {
                return true;
            }

            var staticExtensions = new[] { ".css", ".js", ".map", ".png", ".jpg", ".jpeg", ".gif", ".svg",
                                          ".ico", ".woff", ".woff2", ".ttf", ".eot", ".webp", ".pdf" };

            return staticExtensions.Any(ext => path.EndsWith(ext));
        }

        private string GetClientIpAddress(HttpContext context)
        {
            // Ưu tiên X-Forwarded-For (proxy/load balancer)
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                return forwardedFor.Split(',')[0].Trim();
            }

            var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIp))
            {
                return realIp;
            }

            // Cuối cùng dùng RemoteIpAddress
            return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }
    }
}