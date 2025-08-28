using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net;
using System.Text.Json;
using UserManagementAPI.Models;

namespace UserManagementAPI.Middleware;

/// <summary>
/// Authorization filter that checks if the user has required roles
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class RequireRolesAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _requiredRoles;
    private readonly bool _requireAll;

    /// <summary>
    /// Requires the user to have at least one of the specified roles
    /// </summary>
    /// <param name="roles">Required roles</param>
    public RequireRolesAttribute(params string[] roles)
    {
        _requiredRoles = roles ?? throw new ArgumentNullException(nameof(roles));
        _requireAll = false;
    }

    /// <summary>
    /// Requires the user to have roles based on the specified logic
    /// </summary>
    /// <param name="requireAll">If true, user must have ALL specified roles. If false, user needs at least ONE role.</param>
    /// <param name="roles">Required roles</param>
    public RequireRolesAttribute(bool requireAll, params string[] roles)
    {
        _requiredRoles = roles ?? throw new ArgumentNullException(nameof(roles));
        _requireAll = requireAll;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // Check if user is authenticated
        if (context.HttpContext.User?.Identity?.IsAuthenticated != true)
        {
            context.Result = CreateUnauthorizedResult("User is not authenticated");
            return;
        }

        // Get user roles from context items (set by AuthenticationMiddleware)
        if (context.HttpContext.Items["UserRoles"] is not List<string> userRoles)
        {
            context.Result = CreateForbiddenResult("User roles not found in context");
            return;
        }

        // Check role requirements
        bool hasRequiredRoles = _requireAll 
            ? _requiredRoles.All(role => userRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
            : _requiredRoles.Any(role => userRoles.Contains(role, StringComparer.OrdinalIgnoreCase));

        if (!hasRequiredRoles)
        {
            var username = context.HttpContext.Items["Username"]?.ToString() ?? "Unknown";
            var correlationId = context.HttpContext.Response.Headers.ContainsKey("X-Correlation-ID")
                ? context.HttpContext.Response.Headers["X-Correlation-ID"].ToString()
                : Guid.NewGuid().ToString()[..8];

            var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<RequireRolesAttribute>>();
            
            logger.LogWarning("Authorization failed | User: {Username} | UserRoles: [{UserRoles}] | RequiredRoles: [{RequiredRoles}] | RequireAll: {RequireAll} | Path: {Path} | CorrelationId: {CorrelationId}",
                username,
                string.Join(", ", userRoles),
                string.Join(", ", _requiredRoles),
                _requireAll,
                context.HttpContext.Request.Path,
                correlationId);

            var errorMessage = _requireAll 
                ? $"User must have all of the following roles: {string.Join(", ", _requiredRoles)}"
                : $"User must have at least one of the following roles: {string.Join(", ", _requiredRoles)}";

            context.Result = CreateForbiddenResult(errorMessage);
        }
    }

    private static IActionResult CreateUnauthorizedResult(string message)
    {
        var response = new ApiResponse<object>
        {
            Success = false,
            Message = "Authentication required",
            Data = null,
            Errors = new List<string> { message }
        };

        var enhancedResponse = new
        {
            response.Success,
            response.Message,
            response.Data,
            response.Errors,
            StatusCode = (int)HttpStatusCode.Unauthorized,
            Timestamp = DateTime.UtcNow
        };

        return new UnauthorizedObjectResult(enhancedResponse);
    }

    private static IActionResult CreateForbiddenResult(string message)
    {
        var response = new ApiResponse<object>
        {
            Success = false,
            Message = "Insufficient permissions",
            Data = null,
            Errors = new List<string> { message }
        };

        var enhancedResponse = new
        {
            response.Success,
            response.Message,
            response.Data,
            response.Errors,
            StatusCode = (int)HttpStatusCode.Forbidden,
            Timestamp = DateTime.UtcNow
        };

        return new ObjectResult(enhancedResponse)
        {
            StatusCode = (int)HttpStatusCode.Forbidden
        };
    }
}

/// <summary>
/// Authorization filter that allows access only during development
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class DevelopmentOnlyAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var environment = context.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        
        if (!environment.IsDevelopment())
        {
            var response = new ApiResponse<object>
            {
                Success = false,
                Message = "Not available in production",
                Data = null,
                Errors = new List<string> { "This endpoint is only available in development environment" }
            };

            var enhancedResponse = new
            {
                response.Success,
                response.Message,
                response.Data,
                response.Errors,
                StatusCode = (int)HttpStatusCode.NotFound,
                Timestamp = DateTime.UtcNow
            };

            context.Result = new NotFoundObjectResult(enhancedResponse);
        }
    }
}

/// <summary>
/// Helper extension methods for authentication in controllers
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Gets the authenticated user from the HTTP context
    /// </summary>
    public static AuthenticatedUser? GetAuthenticatedUser(this HttpContext context)
    {
        return context.Items["User"] as AuthenticatedUser;
    }

    /// <summary>
    /// Gets the authenticated user ID from the HTTP context
    /// </summary>
    public static int? GetUserId(this HttpContext context)
    {
        return context.Items["UserId"] as int?;
    }

    /// <summary>
    /// Gets the authenticated username from the HTTP context
    /// </summary>
    public static string? GetUsername(this HttpContext context)
    {
        return context.Items["Username"] as string;
    }

    /// <summary>
    /// Gets the authenticated user's email from the HTTP context
    /// </summary>
    public static string? GetUserEmail(this HttpContext context)
    {
        return context.Items["UserEmail"] as string;
    }

    /// <summary>
    /// Gets the authenticated user's roles from the HTTP context
    /// </summary>
    public static List<string> GetUserRoles(this HttpContext context)
    {
        return context.Items["UserRoles"] as List<string> ?? new List<string>();
    }

    /// <summary>
    /// Checks if the user has a specific role
    /// </summary>
    public static bool HasRole(this HttpContext context, string role)
    {
        var userRoles = context.GetUserRoles();
        return userRoles.Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks if the user has any of the specified roles
    /// </summary>
    public static bool HasAnyRole(this HttpContext context, params string[] roles)
    {
        var userRoles = context.GetUserRoles();
        return roles.Any(role => userRoles.Contains(role, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Checks if the user has all of the specified roles
    /// </summary>
    public static bool HasAllRoles(this HttpContext context, params string[] roles)
    {
        var userRoles = context.GetUserRoles();
        return roles.All(role => userRoles.Contains(role, StringComparer.OrdinalIgnoreCase));
    }
}
