using System.Security.Claims;

namespace UserManagementAPI.Models;

/// <summary>
/// Represents an authenticated user context
/// </summary>
public class AuthenticatedUser
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public Dictionary<string, string> Claims { get; set; } = new();
    public DateTime TokenExpiration { get; set; }
    public string TokenType { get; set; } = "Bearer";
}

/// <summary>
/// Token validation result
/// </summary>
public class AuthTokenValidationResult
{
    public bool IsValid { get; set; }
    public AuthenticatedUser? User { get; set; }
    public string? ErrorMessage { get; set; }
    public TokenValidationError ErrorType { get; set; }
}

/// <summary>
/// Token validation error types
/// </summary>
public enum TokenValidationError
{
    None,
    MissingToken,
    InvalidFormat,
    ExpiredToken,
    InvalidSignature,
    InvalidAudience,
    InvalidIssuer,
    InsufficientPermissions,
    UserNotFound,
    TokenRevoked
}

/// <summary>
/// Authentication configuration options
/// </summary>
public class AuthenticationOptions
{
    public const string SectionName = "Authentication";
    
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int TokenExpirationMinutes { get; set; } = 60;
    public bool ValidateIssuer { get; set; } = true;
    public bool ValidateAudience { get; set; } = true;
    public bool ValidateLifetime { get; set; } = true;
    public bool ValidateIssuerSigningKey { get; set; } = true;
    public List<string> AllowedPaths { get; set; } = new();
    public List<string> PublicPaths { get; set; } = new();
}

/// <summary>
/// API Key configuration
/// </summary>
public class ApiKey
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public DateTime? ExpirationDate { get; set; }
    public bool IsActive { get; set; } = true;
    public Dictionary<string, string> Metadata { get; set; } = new();
}
