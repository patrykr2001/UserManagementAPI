using System.Net;
using System.Security.Claims;
using System.Text.Json;
using UserManagementAPI.Models;
using UserManagementAPI.Services;

namespace UserManagementAPI.Middleware;

/// <summary>
/// Authentication middleware that validates tokens and API keys
/// </summary>
public class AuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthenticationMiddleware> _logger;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public AuthenticationMiddleware(
        RequestDelegate next,
        ILogger<AuthenticationMiddleware> logger,
        IServiceScopeFactory serviceScopeFactory)
    {
        _next = next;
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Response.Headers.ContainsKey("X-Correlation-ID")
            ? context.Response.Headers["X-Correlation-ID"].ToString()
            : Guid.NewGuid().ToString()[..8];

        using var scope = _serviceScopeFactory.CreateScope();
        var tokenValidationService = scope.ServiceProvider.GetRequiredService<ITokenValidationService>();

        // Check if this is a public path that doesn't require authentication
        if (tokenValidationService.IsPublicPath(context.Request.Path))
        {
            _logger.LogDebug("Accessing public path: {Path} | CorrelationId: {CorrelationId}", 
                context.Request.Path, correlationId);
            await _next(context);
            return;
        }

        var authenticationResult = await AuthenticateRequest(context, tokenValidationService, correlationId);
        
        if (!authenticationResult.IsValid)
        {
            await HandleAuthenticationFailure(context, authenticationResult, correlationId);
            return;
        }

        // Add authenticated user information to the HTTP context
        await SetupAuthenticatedContext(context, authenticationResult.User!, correlationId);
        
        await _next(context);
    }

    private async Task<AuthTokenValidationResult> AuthenticateRequest(
        HttpContext context, 
        ITokenValidationService tokenValidationService,
        string correlationId)
    {
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        var apiKeyHeader = context.Request.Headers["X-API-Key"].FirstOrDefault();

        // Try JWT token first
        if (!string.IsNullOrEmpty(authHeader))
        {
            _logger.LogDebug("Attempting JWT authentication | Path: {Path} | CorrelationId: {CorrelationId}", 
                context.Request.Path, correlationId);
            
            return await tokenValidationService.ValidateTokenAsync(authHeader);
        }

        // Try API Key authentication
        if (!string.IsNullOrEmpty(apiKeyHeader))
        {
            _logger.LogDebug("Attempting API Key authentication | Path: {Path} | CorrelationId: {CorrelationId}", 
                context.Request.Path, correlationId);
            
            return await tokenValidationService.ValidateApiKeyAsync(apiKeyHeader);
        }

        // No authentication provided
        _logger.LogWarning("No authentication provided | Path: {Path} | Method: {Method} | IP: {RemoteIP} | CorrelationId: {CorrelationId}",
            context.Request.Path,
            context.Request.Method,
            context.Connection.RemoteIpAddress,
            correlationId);

        return new AuthTokenValidationResult
        {
            IsValid = false,
            ErrorType = TokenValidationError.MissingToken,
            ErrorMessage = "Authentication required"
        };
    }

    private async Task SetupAuthenticatedContext(HttpContext context, AuthenticatedUser user, string correlationId)
    {
        // Create claims for the authenticated user
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new("TokenType", user.TokenType),
            new("CorrelationId", correlationId)
        };

        // Add roles as claims
        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        // Add custom claims
        claims.AddRange(user.Claims.Select(kvp => new Claim(kvp.Key, kvp.Value)));

        // Create identity and principal
        var identity = new ClaimsIdentity(claims, "JWT");
        var principal = new ClaimsPrincipal(identity);

        // Set the user on the HTTP context
        context.User = principal;

        // Add user information to items for easy access in controllers
        context.Items["User"] = user;
        context.Items["UserId"] = user.UserId;
        context.Items["Username"] = user.Username;
        context.Items["UserEmail"] = user.Email;
        context.Items["UserRoles"] = user.Roles;
        context.Items["TokenType"] = user.TokenType;

        _logger.LogInformation("User authenticated successfully | UserId: {UserId} | Username: {Username} | TokenType: {TokenType} | Path: {Path} | CorrelationId: {CorrelationId}",
            user.UserId,
            user.Username,
            user.TokenType,
            context.Request.Path,
            correlationId);

        await Task.CompletedTask;
    }

    private async Task HandleAuthenticationFailure(HttpContext context, AuthTokenValidationResult result, string correlationId)
    {
        var statusCode = GetStatusCodeForError(result.ErrorType);
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        if (!context.Response.Headers.ContainsKey("X-Correlation-ID"))
        {
            context.Response.Headers.Append("X-Correlation-ID", correlationId);
        }

        var errorResponse = new ApiResponse<object>
        {
            Success = false,
            Message = GetErrorMessage(result.ErrorType),
            Data = null,
            Errors = new List<string> { result.ErrorMessage ?? "Authentication failed" }
        };

        // Add additional context for the error
        var enhancedResponse = new
        {
            errorResponse.Success,
            errorResponse.Message,
            errorResponse.Data,
            errorResponse.Errors,
            StatusCode = statusCode,
            ErrorType = result.ErrorType.ToString(),
            CorrelationId = correlationId,
            Timestamp = DateTime.UtcNow,
            Path = context.Request.Path.Value,
            Method = context.Request.Method,
            Hint = GetAuthenticationHint(result.ErrorType)
        };

        _logger.LogWarning("Authentication failed | ErrorType: {ErrorType} | Error: {Error} | Path: {Path} | Method: {Method} | IP: {RemoteIP} | CorrelationId: {CorrelationId}",
            result.ErrorType,
            result.ErrorMessage,
            context.Request.Path,
            context.Request.Method,
            context.Connection.RemoteIpAddress,
            correlationId);

        var jsonResponse = JsonSerializer.Serialize(enhancedResponse, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        });

        await context.Response.WriteAsync(jsonResponse);
    }

    private static int GetStatusCodeForError(TokenValidationError errorType)
    {
        return errorType switch
        {
            TokenValidationError.MissingToken => (int)HttpStatusCode.Unauthorized,
            TokenValidationError.InvalidFormat => (int)HttpStatusCode.Unauthorized,
            TokenValidationError.ExpiredToken => (int)HttpStatusCode.Unauthorized,
            TokenValidationError.InvalidSignature => (int)HttpStatusCode.Unauthorized,
            TokenValidationError.InvalidAudience => (int)HttpStatusCode.Unauthorized,
            TokenValidationError.InvalidIssuer => (int)HttpStatusCode.Unauthorized,
            TokenValidationError.InsufficientPermissions => (int)HttpStatusCode.Forbidden,
            TokenValidationError.UserNotFound => (int)HttpStatusCode.Unauthorized,
            TokenValidationError.TokenRevoked => (int)HttpStatusCode.Unauthorized,
            _ => (int)HttpStatusCode.Unauthorized
        };
    }

    private static string GetErrorMessage(TokenValidationError errorType)
    {
        return errorType switch
        {
            TokenValidationError.MissingToken => "Authentication required",
            TokenValidationError.InvalidFormat => "Invalid authentication format",
            TokenValidationError.ExpiredToken => "Authentication token has expired",
            TokenValidationError.InvalidSignature => "Invalid authentication signature",
            TokenValidationError.InvalidAudience => "Invalid token audience",
            TokenValidationError.InvalidIssuer => "Invalid token issuer",
            TokenValidationError.InsufficientPermissions => "Insufficient permissions",
            TokenValidationError.UserNotFound => "User not found",
            TokenValidationError.TokenRevoked => "Authentication token has been revoked",
            _ => "Authentication failed"
        };
    }

    private static string GetAuthenticationHint(TokenValidationError errorType)
    {
        return errorType switch
        {
            TokenValidationError.MissingToken => "Include 'Authorization: Bearer <token>' header or 'X-API-Key: <key>' header",
            TokenValidationError.InvalidFormat => "Ensure the token format is correct",
            TokenValidationError.ExpiredToken => "Please obtain a new authentication token",
            TokenValidationError.InvalidSignature => "The token signature is invalid",
            TokenValidationError.InvalidAudience => "The token audience does not match this API",
            TokenValidationError.InvalidIssuer => "The token issuer is not trusted",
            TokenValidationError.InsufficientPermissions => "Your account does not have the required permissions",
            TokenValidationError.UserNotFound => "The user associated with this token was not found",
            TokenValidationError.TokenRevoked => "Please obtain a new authentication token",
            _ => "Please check your authentication credentials"
        };
    }
}

/// <summary>
/// Extension method to register the authentication middleware
/// </summary>
public static class AuthenticationMiddlewareExtensions
{
    public static IApplicationBuilder UseTokenAuthentication(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AuthenticationMiddleware>();
    }
}
