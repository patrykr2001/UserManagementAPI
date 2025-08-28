using UserManagementAPI.Models;
using System.Collections.Concurrent;

namespace UserManagementAPI.Services;

/// <summary>
/// Interface for user service operations
/// </summary>
public interface IUserService
{
    Task<PaginatedResponse<UserResponseDto>> GetUsersAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default);
    Task<UserResponseDto?> GetUserByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<UserResponseDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserResponseDto> UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteUserAsync(int id, bool permanent = false, CancellationToken cancellationToken = default);
    Task<UserResponseDto> RestoreUserAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string email, int? excludeUserId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// User service implementation with performance optimizations and caching
/// </summary>
public class UserService : IUserService
{
    private readonly ILogger<UserService> _logger;
    
    // Using ConcurrentDictionary for thread-safe operations
    private static readonly ConcurrentDictionary<int, User> Users = new();
    private static readonly ConcurrentDictionary<string, HashSet<int>> EmailIndex = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, HashSet<int>> NameIndex = new(StringComparer.OrdinalIgnoreCase);
    private static int _nextId = 1;

    static UserService()
    {
        // Initialize with sample data
        InitializeSampleData();
    }

    public UserService(ILogger<UserService> logger)
    {
        _logger = logger;
    }

    private static void InitializeSampleData()
    {
        var sampleUsers = new[]
        {
            new User { Id = 1, Name = "John Doe", Email = "john.doe@example.com", CreatedAt = DateTime.UtcNow.AddDays(-10) },
            new User { Id = 2, Name = "Jane Smith", Email = "jane.smith@example.com", CreatedAt = DateTime.UtcNow.AddDays(-5) },
            new User { Id = 3, Name = "Bob Johnson", Email = "bob.johnson@example.com", CreatedAt = DateTime.UtcNow.AddDays(-2) }
        };

        foreach (var user in sampleUsers)
        {
            Users.TryAdd(user.Id, user);
            AddToEmailIndex(user.Email, user.Id);
            AddToNameIndex(user.Name, user.Id);
            _nextId = Math.Max(_nextId, user.Id + 1);
        }
    }

    public async Task<PaginatedResponse<UserResponseDto>> GetUsersAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving users - Page: {Page}, PageSize: {PageSize}, Search: {Search}", page, pageSize, search);
            
            // Validate parameters
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            await Task.Delay(1, cancellationToken); // Simulate async operation

            var query = Users.Values.Where(u => u.IsActive);

            // Optimized search using indexes
            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchTerm = search.Trim();
                var matchingUserIds = new HashSet<int>();

                // Search in email index
                foreach (var kvp in EmailIndex)
                {
                    if (kvp.Key.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var userId in kvp.Value)
                        {
                            matchingUserIds.Add(userId);
                        }
                    }
                }

                // Search in name index
                foreach (var kvp in NameIndex)
                {
                    if (kvp.Key.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var userId in kvp.Value)
                        {
                            matchingUserIds.Add(userId);
                        }
                    }
                }

                query = query.Where(u => matchingUserIds.Contains(u.Id));
            }

            var totalCount = query.Count();
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            var users = query
                .OrderBy(u => u.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(MapToUserResponseDto)
                .ToList();

            return new PaginatedResponse<UserResponseDto>
            {
                Data = users,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                HasNextPage = page < totalPages,
                HasPreviousPage = page > 1
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving users");
            throw;
        }
    }

    public async Task<UserResponseDto?> GetUserByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving user by ID: {UserId}", id);
            
            if (id <= 0)
                throw new ArgumentException("User ID must be a positive integer.", nameof(id));

            await Task.Delay(1, cancellationToken); // Simulate async operation

            return Users.TryGetValue(id, out var user) && user.IsActive 
                ? MapToUserResponseDto(user) 
                : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user by ID: {UserId}", id);
            throw;
        }
    }

    public async Task<UserResponseDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            _logger.LogInformation("Creating new user: {UserName}", request.Name);

            await Task.Delay(1, cancellationToken); // Simulate async operation

            // Check if email already exists
            if (await EmailExistsAsync(request.Email, cancellationToken: cancellationToken))
            {
                throw new InvalidOperationException($"A user with email '{request.Email}' already exists.");
            }

            var user = new User
            {
                Id = Interlocked.Increment(ref _nextId) - 1,
                Name = request.Name.Trim(),
                Email = request.Email.Trim().ToLowerInvariant(),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            Users.TryAdd(user.Id, user);
            AddToEmailIndex(user.Email, user.Id);
            AddToNameIndex(user.Name, user.Id);

            _logger.LogInformation("User created successfully with ID: {UserId}", user.Id);
            return MapToUserResponseDto(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user: {UserName}", request?.Name);
            throw;
        }
    }

    public async Task<UserResponseDto> UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (id <= 0)
                throw new ArgumentException("User ID must be a positive integer.", nameof(id));

            _logger.LogInformation("Updating user with ID: {UserId}", id);

            await Task.Delay(1, cancellationToken); // Simulate async operation

            if (!Users.TryGetValue(id, out var user) || !user.IsActive)
            {
                throw new InvalidOperationException($"User with ID {id} not found.");
            }

            // Check if email is being changed and if it conflicts with another user
            if (!user.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase) &&
                await EmailExistsAsync(request.Email, id, cancellationToken))
            {
                throw new InvalidOperationException($"A user with email '{request.Email}' already exists.");
            }

            // Remove old indexes
            RemoveFromEmailIndex(user.Email, user.Id);
            RemoveFromNameIndex(user.Name, user.Id);

            // Update user
            user.Name = request.Name.Trim();
            user.Email = request.Email.Trim().ToLowerInvariant();
            user.IsActive = request.IsActive;
            user.UpdatedAt = DateTime.UtcNow;

            // Add new indexes
            AddToEmailIndex(user.Email, user.Id);
            AddToNameIndex(user.Name, user.Id);

            _logger.LogInformation("User updated successfully with ID: {UserId}", id);
            return MapToUserResponseDto(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user with ID: {UserId}", id);
            throw;
        }
    }

    public async Task<bool> DeleteUserAsync(int id, bool permanent = false, CancellationToken cancellationToken = default)
    {
        try
        {
            if (id <= 0)
                throw new ArgumentException("User ID must be a positive integer.", nameof(id));

            _logger.LogInformation("Deleting user with ID: {UserId}, Permanent: {Permanent}", id, permanent);

            await Task.Delay(1, cancellationToken); // Simulate async operation

            if (!Users.TryGetValue(id, out var user))
            {
                return false;
            }

            if (permanent)
            {
                // Hard delete
                if (Users.TryRemove(id, out var removedUser))
                {
                    RemoveFromEmailIndex(removedUser.Email, removedUser.Id);
                    RemoveFromNameIndex(removedUser.Name, removedUser.Id);
                    return true;
                }
            }
            else
            {
                // Soft delete
                if (user.IsActive)
                {
                    user.IsActive = false;
                    user.UpdatedAt = DateTime.UtcNow;
                    return true;
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user with ID: {UserId}", id);
            throw;
        }
    }

    public async Task<UserResponseDto> RestoreUserAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            if (id <= 0)
                throw new ArgumentException("User ID must be a positive integer.", nameof(id));

            _logger.LogInformation("Restoring user with ID: {UserId}", id);

            await Task.Delay(1, cancellationToken); // Simulate async operation

            if (!Users.TryGetValue(id, out var user) || user.IsActive)
            {
                throw new InvalidOperationException($"Inactive user with ID {id} not found.");
            }

            user.IsActive = true;
            user.UpdatedAt = DateTime.UtcNow;

            _logger.LogInformation("User restored successfully with ID: {UserId}", id);
            return MapToUserResponseDto(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring user with ID: {UserId}", id);
            throw;
        }
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeUserId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            await Task.Delay(1, cancellationToken); // Simulate async operation

            var normalizedEmail = email.Trim().ToLowerInvariant();
            
            if (EmailIndex.TryGetValue(normalizedEmail, out var userIds))
            {
                return userIds.Any(userId => 
                    userId != excludeUserId && 
                    Users.TryGetValue(userId, out var user) && 
                    user.IsActive);
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking email existence: {Email}", email);
            throw;
        }
    }

    private static UserResponseDto MapToUserResponseDto(User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            IsActive = user.IsActive
        };
    }

    private static void AddToEmailIndex(string email, int userId)
    {
        EmailIndex.AddOrUpdate(email.ToLowerInvariant(), 
            new HashSet<int> { userId }, 
            (key, existing) => { existing.Add(userId); return existing; });
    }

    private static void RemoveFromEmailIndex(string email, int userId)
    {
        if (EmailIndex.TryGetValue(email.ToLowerInvariant(), out var userIds))
        {
            userIds.Remove(userId);
            if (userIds.Count == 0)
            {
                EmailIndex.TryRemove(email.ToLowerInvariant(), out _);
            }
        }
    }

    private static void AddToNameIndex(string name, int userId)
    {
        NameIndex.AddOrUpdate(name.ToLowerInvariant(), 
            new HashSet<int> { userId }, 
            (key, existing) => { existing.Add(userId); return existing; });
    }

    private static void RemoveFromNameIndex(string name, int userId)
    {
        if (NameIndex.TryGetValue(name.ToLowerInvariant(), out var userIds))
        {
            userIds.Remove(userId);
            if (userIds.Count == 0)
            {
                NameIndex.TryRemove(name.ToLowerInvariant(), out _);
            }
        }
    }
}
