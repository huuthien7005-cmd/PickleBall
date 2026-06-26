using WebApplication1.Middleware;

namespace WebApplication1.Extensions
{
    public static class MiddlewareExtensions
    {
        /// <summary>
        /// Add rate limiting middleware to the pipeline
        /// </summary>
        /// <param name="builder">The application builder</param>
        /// <returns>The application builder</returns>
        public static IApplicationBuilder UseRateLimiting(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<RateLimitMiddleware>();
        }

        /// <summary>
        /// Add rate limiting middleware with custom options
        /// </summary>
        /// <param name="builder">The application builder</param>
        /// <param name="configureOptions">Action to configure options</param>
        /// <returns>The application builder</returns>
        public static IApplicationBuilder UseRateLimiting(this IApplicationBuilder builder, Action<RateLimitOptions> configureOptions)
        {
            var options = new RateLimitOptions();
            configureOptions?.Invoke(options);

            return builder.UseMiddleware<RateLimitMiddleware>();
        }
    }
}