using System.ComponentModel.DataAnnotations;
using UserManagementAPI.Validation;

namespace UserManagementAPI.Models;

/// <summary>
/// Response DTO for user data
/// </summary>
public class UserResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// Request DTO for creating a new user with enhanced validation
/// </summary>
public class CreateUserRequest
{
    [Required(ErrorMessage = "Name is required")]
    [ValidName]
    [NoProfanity]
    public string Name { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Email is required")]
    [ValidEmail]
    public string Email { get; set; } = string.Empty;
}

/// <summary>
/// Request DTO for updating an existing user with enhanced validation
/// </summary>
public class UpdateUserRequest
{
    [Required(ErrorMessage = "Name is required")]
    [ValidName]
    [NoProfanity]
    public string Name { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Email is required")]
    [ValidEmail]
    public string Email { get; set; } = string.Empty;
    
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Generic paginated response wrapper
/// </summary>
public class PaginatedResponse<T>
{
    public List<T> Data { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
}

/// <summary>
/// Standard API response wrapper
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Error response for validation failures
/// </summary>
public class ValidationErrorResponse
{
    public string Message { get; set; } = "Validation failed";
    public Dictionary<string, List<string>> Errors { get; set; } = new();
}
