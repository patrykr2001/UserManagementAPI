using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using UserManagementAPI.Models;

namespace UserManagementAPI.Services;

/// <summary>
/// Interface for token validation service
/// </summary>
public interface ITokenValidationService
{
    Task<AuthTokenValidationResult> ValidateTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<AuthTokenValidationResult> ValidateApiKeyAsync(string apiKey, CancellationToken cancellationToken = default);
    bool IsPublicPath(string path);
}

/// <summary>
/// Service for validating JWT tokens and API keys
/// </summary>
public class TokenValidationService : ITokenValidationService
{
    private readonly AuthenticationOptions _authOptions;
    private readonly ILogger<TokenValidationService> _logger;
    private readonly JwtSecurityTokenHandler _tokenHandler;
    private readonly List<ApiKey> _apiKeys;

    public TokenValidationService(
        IOptions<AuthenticationOptions> authOptions, 
        ILogger<TokenValidationService> logger)
    {
        _authOptions = authOptions.Value;
        _logger = logger;
        _tokenHandler = new JwtSecurityTokenHandler();
        
        // In a real application, these would come from a database or secure configuration
        _apiKeys = InitializeApiKeys();
    }

    public async Task<AuthTokenValidationResult> ValidateTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return new AuthTokenValidationResult
                {
                    IsValid = false,
                    ErrorType = TokenValidationError.MissingToken,
                    ErrorMessage = "Token is missing or empty"
                };
            }

            // Remove "Bearer " prefix if present
            if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = token["Bearer ".Length..];
            }

            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = _authOptions.ValidateIssuer,
                ValidIssuer = _authOptions.Issuer,
                ValidateAudience = _authOptions.ValidateAudience,
                ValidAudience = _authOptions.Audience,
                ValidateLifetime = _authOptions.ValidateLifetime,
                ValidateIssuerSigningKey = _authOptions.ValidateIssuerSigningKey,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_authOptions.SecretKey)),
                ClockSkew = TimeSpan.Zero // Remove default 5-minute tolerance
            };

            var principal = _tokenHandler.ValidateToken(token, tokenValidationParameters, out var validatedToken);

            var jwtToken = validatedToken as JwtSecurityToken;
            if (jwtToken == null)
            {
                return new AuthTokenValidationResult
                {
                    IsValid = false,
                    ErrorType = TokenValidationError.InvalidFormat,
                    ErrorMessage = "Invalid token format"
                };
            }

            var user = ExtractUserFromToken(jwtToken);
            
            _logger.LogDebug("Token validated successfully for user {UserId}", user.UserId);

            return new AuthTokenValidationResult
            {
                IsValid = true,
                User = user,
                ErrorType = TokenValidationError.None
            };
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogWarning("Token validation failed: Token has expired");
            return new AuthTokenValidationResult
            {
                IsValid = false,
                ErrorType = TokenValidationError.ExpiredToken,
                ErrorMessage = "Token has expired"
            };
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            _logger.LogWarning("Token validation failed: Invalid signature");
            return new AuthTokenValidationResult
            {
                IsValid = false,
                ErrorType = TokenValidationError.InvalidSignature,
                ErrorMessage = "Invalid token signature"
            };
        }
        catch (SecurityTokenInvalidAudienceException)
        {
            _logger.LogWarning("Token validation failed: Invalid audience");
            return new AuthTokenValidationResult
            {
                IsValid = false,
                ErrorType = TokenValidationError.InvalidAudience,
                ErrorMessage = "Invalid token audience"
            };
        }
        catch (SecurityTokenInvalidIssuerException)
        {
            _logger.LogWarning("Token validation failed: Invalid issuer");
            return new AuthTokenValidationResult
            {
                IsValid = false,
                ErrorType = TokenValidationError.InvalidIssuer,
                ErrorMessage = "Invalid token issuer"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Token validation failed with unexpected error");
            return new AuthTokenValidationResult
            {
                IsValid = false,
                ErrorType = TokenValidationError.InvalidFormat,
                ErrorMessage = "Token validation failed"
            };
        }
    }

    public async Task<AuthTokenValidationResult> ValidateApiKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Simulate async operation

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new AuthTokenValidationResult
            {
                IsValid = false,
                ErrorType = TokenValidationError.MissingToken,
                ErrorMessage = "API key is missing"
            };
        }

        var validApiKey = _apiKeys.FirstOrDefault(k => 
            k.Key == apiKey && 
            k.IsActive && 
            (k.ExpirationDate == null || k.ExpirationDate > DateTime.UtcNow));

        if (validApiKey == null)
        {
            _logger.LogWarning("Invalid API key attempted: {ApiKeyPrefix}", apiKey[..Math.Min(8, apiKey.Length)] + "***");
            return new AuthTokenValidationResult
            {
                IsValid = false,
                ErrorType = TokenValidationError.InvalidFormat,
                ErrorMessage = "Invalid API key"
            };
        }

        var user = new AuthenticatedUser
        {
            UserId = 0, // System user for API keys
            Username = validApiKey.Name,
            Email = "system@api.local",
            Roles = validApiKey.Roles,
            TokenType = "ApiKey",
            TokenExpiration = validApiKey.ExpirationDate ?? DateTime.MaxValue
        };

        foreach (var metadata in validApiKey.Metadata)
        {
            user.Claims.Add(metadata.Key, metadata.Value);
        }

        _logger.LogDebug("API key validated successfully for {ApiKeyName}", validApiKey.Name);

        return new AuthTokenValidationResult
        {
            IsValid = true,
            User = user,
            ErrorType = TokenValidationError.None
        };
    }

    public bool IsPublicPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        // Normalize the path
        path = path.TrimEnd('/').ToLowerInvariant();

        // Check if the path is in the public paths list
        return _authOptions.PublicPaths.Any(publicPath =>
        {
            var normalizedPublicPath = publicPath.TrimEnd('/').ToLowerInvariant();
            
            // Support wildcard matching
            if (normalizedPublicPath.EndsWith("*"))
            {
                var prefix = normalizedPublicPath[..^1];
                return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
            }
            
            return string.Equals(path, normalizedPublicPath, StringComparison.OrdinalIgnoreCase);
        });
    }

    private AuthenticatedUser ExtractUserFromToken(JwtSecurityToken jwtToken)
    {
        var user = new AuthenticatedUser
        {
            TokenType = "Bearer",
            TokenExpiration = jwtToken.ValidTo
        };

        foreach (var claim in jwtToken.Claims)
        {
            switch (claim.Type)
            {
                case ClaimTypes.NameIdentifier:
                case "sub":
                    if (int.TryParse(claim.Value, out var userId))
                        user.UserId = userId;
                    break;
                    
                case ClaimTypes.Name:
                case "name":
                    user.Username = claim.Value;
                    break;
                    
                case ClaimTypes.Email:
                case "email":
                    user.Email = claim.Value;
                    break;
                    
                case ClaimTypes.Role:
                case "role":
                    user.Roles.Add(claim.Value);
                    break;
                    
                default:
                    user.Claims[claim.Type] = claim.Value;
                    break;
            }
        }

        return user;
    }

    private List<ApiKey> InitializeApiKeys()
    {
        // In a real application, these would be loaded from configuration or database
        return new List<ApiKey>
        {
            new()
            {
                Key = "dev-api-key-12345",
                Name = "Development API Key",
                Roles = new List<string> { "User", "Developer" },
                IsActive = true,
                Metadata = new Dictionary<string, string>
                {
                    { "Environment", "Development" },
                    { "Application", "UserManagementAPI" }
                }
            },
            new()
            {
                Key = "admin-api-key-67890",
                Name = "Admin API Key",
                Roles = new List<string> { "User", "Admin" },
                IsActive = true,
                ExpirationDate = DateTime.UtcNow.AddYears(1),
                Metadata = new Dictionary<string, string>
                {
                    { "Environment", "Production" },
                    { "Application", "UserManagementAPI" },
                    { "Level", "Admin" }
                }
            }
        };
    }
}
