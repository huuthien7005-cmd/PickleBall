using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebApplication1.Helpers.Filters
{
    public class AdminAuthorizationAttribute : Attribute, IAuthorizationFilter
    {
        private readonly ILogger<AdminAuthorizationAttribute> _logger;

        public AdminAuthorizationAttribute()
        {
        }

        public AdminAuthorizationAttribute(ILogger<AdminAuthorizationAttribute> logger)
        {
            _logger = logger;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            if (!context.HttpContext.User.Identity?.IsAuthenticated ?? true)
            {
                _logger?.LogWarning("Unauthorized access attempt to admin area");
                context.Result = new RedirectToActionResult("Login", "Account", new { area = "Identity" });
                return;
            }

            // Check if user has admin role
            var isAdmin = context.HttpContext.User.HasClaim("role", "Admin") ||
                         context.HttpContext.User.IsInRole("Admin");

            if (!isAdmin)
            {
                _logger?.LogWarning($"Access denied for user {context.HttpContext.User.Identity?.Name} to admin area");
                context.Result = new RedirectToActionResult("AccessDenied", "Account", new { area = "Identity" });
                return;
            }

            _logger?.LogInformation($"Admin access granted for user {context.HttpContext.User.Identity?.Name}");
        }
    }
}