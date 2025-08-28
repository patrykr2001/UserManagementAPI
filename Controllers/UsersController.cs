using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.Models;
using UserManagementAPI.Services;
using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserService userService, ILogger<UsersController> logger)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Retrieves all users with optional pagination and filtering
    /// </summary>
    /// <param name="page">Page number for pagination (default: 1)</param>
    /// <param name="pageSize">Number of items per page (default: 10, max: 100)</param>
    /// <param name="search">Search term to filter users by name or email</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of users with pagination metadata</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<UserResponseDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> GetUsers(
        [FromQuery, Range(1, int.MaxValue)] int page = 1, 
        [FromQuery, Range(1, 100)] int pageSize = 10, 
        [FromQuery, MaxLength(100)] string? search = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Getting users - Page: {Page}, PageSize: {PageSize}, Search: {Search}", 
                page, pageSize, search);

            var result = await _userService.GetUsersAsync(page, pageSize, search, cancellationToken);
            return Ok(result);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Get users operation was cancelled");
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Operation was cancelled",
                Errors = { "The request was cancelled by the client" }
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid arguments provided for GetUsers");
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Invalid parameters provided",
                Errors = { ex.Message }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while getting users");
            throw; // Let global exception handler deal with it
        }
    }

    /// <summary>
    /// Retrieves a specific user by ID
    /// </summary>
    /// <param name="id">The user ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>User details if found</returns>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> GetUser([FromRoute, Range(1, int.MaxValue)] int id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Getting user with ID: {UserId}", id);

            var user = await _userService.GetUserByIdAsync(id, cancellationToken);
            if (user == null)
            {
                _logger.LogWarning("User with ID {UserId} not found", id);
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"User with ID {id} not found"
                });
            }

            return Ok(new ApiResponse<UserResponseDto>
            {
                Success = true,
                Message = "User retrieved successfully",
                Data = user
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid user ID: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Invalid user ID",
                Errors = { ex.Message }
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Get user operation was cancelled for ID: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Operation was cancelled",
                Errors = { "The request was cancelled by the client" }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while getting user with ID: {UserId}", id);
            throw; // Let global exception handler deal with it
        }
    }

    /// <summary>
    /// Creates a new user
    /// </summary>
    /// <param name="request">User creation data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created user details</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), 201)]
    [ProducesResponseType(typeof(ValidationErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 409)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating new user: {UserName}", request?.Name);

            if (request == null)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Request body is required",
                    Errors = { "User data must be provided" }
                });
            }

            if (!ModelState.IsValid)
            {
                var validationErrors = new ValidationErrorResponse();
                foreach (var error in ModelState)
                {
                    validationErrors.Errors[error.Key] = error.Value?.Errors.Select(e => e.ErrorMessage).ToList() ?? new List<string>();
                }
                return BadRequest(validationErrors);
            }

            var user = await _userService.CreateUserAsync(request, cancellationToken);

            _logger.LogInformation("User created successfully with ID: {UserId}", user.Id);

            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, new ApiResponse<UserResponseDto>
            {
                Success = true,
                Message = "User created successfully",
                Data = user
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Conflict while creating user: {UserName}", request?.Name);
            return Conflict(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message,
                Errors = { ex.Message }
            });
        }
        catch (ArgumentNullException ex)
        {
            _logger.LogWarning(ex, "Invalid request data for user creation");
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Invalid request data",
                Errors = { ex.Message }
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Create user operation was cancelled for: {UserName}", request?.Name);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Operation was cancelled",
                Errors = { "The request was cancelled by the client" }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while creating user: {UserName}", request?.Name);
            throw; // Let global exception handler deal with it
        }
    }

    /// <summary>
    /// Updates an existing user's details
    /// </summary>
    /// <param name="id">The user ID to update</param>
    /// <param name="request">Updated user data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated user details</returns>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), 200)]
    [ProducesResponseType(typeof(ValidationErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(typeof(ApiResponse<object>), 409)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> UpdateUser([FromRoute, Range(1, int.MaxValue)] int id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Updating user with ID: {UserId}", id);

            if (request == null)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Request body is required",
                    Errors = { "User data must be provided" }
                });
            }

            if (!ModelState.IsValid)
            {
                var validationErrors = new ValidationErrorResponse();
                foreach (var error in ModelState)
                {
                    validationErrors.Errors[error.Key] = error.Value?.Errors.Select(e => e.ErrorMessage).ToList() ?? new List<string>();
                }
                return BadRequest(validationErrors);
            }

            var user = await _userService.UpdateUserAsync(id, request, cancellationToken);

            _logger.LogInformation("User with ID {UserId} updated successfully", id);

            return Ok(new ApiResponse<UserResponseDto>
            {
                Success = true,
                Message = "User updated successfully",
                Data = user
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Error updating user with ID: {UserId}", id);
            
            if (ex.Message.Contains("not found"))
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            
            return Conflict(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message,
                Errors = { ex.Message }
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid arguments for updating user with ID: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Invalid user ID or request data",
                Errors = { ex.Message }
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Update user operation was cancelled for ID: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Operation was cancelled",
                Errors = { "The request was cancelled by the client" }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while updating user with ID: {UserId}", id);
            throw; // Let global exception handler deal with it
        }
    }

    /// <summary>
    /// Deletes a user by ID (soft delete)
    /// </summary>
    /// <param name="id">The user ID to delete</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content if successful</returns>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> DeleteUser([FromRoute, Range(1, int.MaxValue)] int id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Deleting user with ID: {UserId}", id);

            var success = await _userService.DeleteUserAsync(id, permanent: false, cancellationToken);
            if (!success)
            {
                _logger.LogWarning("User with ID {UserId} not found for deletion", id);
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"User with ID {id} not found"
                });
            }

            _logger.LogInformation("User with ID {UserId} deleted successfully", id);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid user ID for deletion: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Invalid user ID",
                Errors = { ex.Message }
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Delete user operation was cancelled for ID: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Operation was cancelled",
                Errors = { "The request was cancelled by the client" }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while deleting user with ID: {UserId}", id);
            throw; // Let global exception handler deal with it
        }
    }

    /// <summary>
    /// Permanently deletes a user by ID (hard delete)
    /// </summary>
    /// <param name="id">The user ID to permanently delete</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content if successful</returns>
    [HttpDelete("{id:int}/permanent")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> PermanentlyDeleteUser([FromRoute, Range(1, int.MaxValue)] int id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Permanently deleting user with ID: {UserId}", id);

            var success = await _userService.DeleteUserAsync(id, permanent: true, cancellationToken);
            if (!success)
            {
                _logger.LogWarning("User with ID {UserId} not found for permanent deletion", id);
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"User with ID {id} not found"
                });
            }

            _logger.LogInformation("User with ID {UserId} permanently deleted", id);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid user ID for permanent deletion: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Invalid user ID",
                Errors = { ex.Message }
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Permanent delete user operation was cancelled for ID: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Operation was cancelled",
                Errors = { "The request was cancelled by the client" }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while permanently deleting user with ID: {UserId}", id);
            throw; // Let global exception handler deal with it
        }
    }

    /// <summary>
    /// Restores a soft-deleted user
    /// </summary>
    /// <param name="id">The user ID to restore</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Restored user details</returns>
    [HttpPatch("{id:int}/restore")]
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> RestoreUser([FromRoute, Range(1, int.MaxValue)] int id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Restoring user with ID: {UserId}", id);

            var user = await _userService.RestoreUserAsync(id, cancellationToken);

            _logger.LogInformation("User with ID {UserId} restored successfully", id);

            return Ok(new ApiResponse<UserResponseDto>
            {
                Success = true,
                Message = "User restored successfully",
                Data = user
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Error restoring user with ID: {UserId}", id);
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid user ID for restoration: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Invalid user ID",
                Errors = { ex.Message }
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Restore user operation was cancelled for ID: {UserId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Operation was cancelled",
                Errors = { "The request was cancelled by the client" }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while restoring user with ID: {UserId}", id);
            throw; // Let global exception handler deal with it
        }
    }
}
