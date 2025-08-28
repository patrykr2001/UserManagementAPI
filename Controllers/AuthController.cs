using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.Models;
using UserManagementAPI.Middleware;

namespace UserManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly ILogger<AuthController> _logger;

    public AuthController(ILogger<AuthController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Public endpoint to test authentication middleware - no auth required
    /// </summary>
    [HttpGet("public")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    public IActionResult PublicEndpoint()
    {
        var response = new ApiResponse<object>
        {
            Success = true,
            Message = "This is a public endpoint, no authentication required",
            Data = new
            {
                Timestamp = DateTime.UtcNow,
                Message = "Hello from public endpoint!",
                Hint = "Try accessing /api/auth/protected or /api/users endpoints with authentication"
            }
        };

        return Ok(response);
    }

    /// <summary>
    /// Protected endpoint that requires authentication - demonstrates the middleware
    /// </summary>
    [HttpGet("protected")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public IActionResult ProtectedEndpoint()
    {
        var user = HttpContext.GetAuthenticatedUser();
        var userId = HttpContext.GetUserId();
        var username = HttpContext.GetUsername();
        var userEmail = HttpContext.GetUserEmail();
        var userRoles = HttpContext.GetUserRoles();

        var response = new ApiResponse<object>
        {
            Success = true,
            Message = "Successfully authenticated!",
            Data = new
            {
                UserId = userId,
                Username = username,
                Email = userEmail,
                Roles = userRoles,
                TokenType = user?.TokenType,
                TokenExpiration = user?.TokenExpiration,
                Timestamp = DateTime.UtcNow,
                Message = "You have successfully accessed a protected endpoint!"
            }
        };

        _logger.LogInformation("Protected endpoint accessed by user {UserId} ({Username})", userId, username);

        return Ok(response);
    }

    /// <summary>
    /// Admin-only endpoint that requires Admin role
    /// </summary>
    [HttpGet("admin-only")]
    [RequireRoles("Admin")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    public IActionResult AdminOnlyEndpoint()
    {
        var user = HttpContext.GetAuthenticatedUser();
        var username = HttpContext.GetUsername();
        var userRoles = HttpContext.GetUserRoles();

        var response = new ApiResponse<object>
        {
            Success = true,
            Message = "Admin access granted!",
            Data = new
            {
                Username = username,
                Roles = userRoles,
                TokenType = user?.TokenType,
                Timestamp = DateTime.UtcNow,
                Message = "You have successfully accessed an admin-only endpoint!"
            }
        };

        _logger.LogInformation("Admin endpoint accessed by user {Username} with roles: {Roles}", username, string.Join(", ", userRoles));

        return Ok(response);
    }

    /// <summary>
    /// Development-only endpoint
    /// </summary>
    [HttpGet("dev-info")]
    [DevelopmentOnly]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public IActionResult DevelopmentInfo()
    {
        var response = new ApiResponse<object>
        {
            Success = true,
            Message = "Development environment information",
            Data = new
            {
                Environment = "Development",
                Timestamp = DateTime.UtcNow,
                ApiKeys = new
                {
                    DeveloperKey = "dev-api-key-12345",
                    AdminKey = "admin-api-key-67890"
                },
                Instructions = new
                {
                    JwtToken = "Use Authorization: Bearer <jwt-token>",
                    ApiKey = "Use X-API-Key: <api-key>"
                },
                SampleRequests = new
                {
                    WithApiKey = "curl -H \"X-API-Key: dev-api-key-12345\" http://localhost:5000/api/auth/protected",
                    WithoutAuth = "curl http://localhost:5000/api/auth/public"
                }
            }
        };

        return Ok(response);
    }

    /// <summary>
    /// Endpoint to test multiple role requirements
    /// </summary>
    [HttpGet("multi-role")]
    [RequireRoles("User", "Developer")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    public IActionResult MultiRoleEndpoint()
    {
        var username = HttpContext.GetUsername();
        var userRoles = HttpContext.GetUserRoles();

        var response = new ApiResponse<object>
        {
            Success = true,
            Message = "Multi-role access granted!",
            Data = new
            {
                Username = username,
                UserRoles = userRoles,
                RequiredRoles = new[] { "User", "Developer" },
                RoleLogic = "Requires at least one of the specified roles",
                Timestamp = DateTime.UtcNow
            }
        };

        return Ok(response);
    }
}
