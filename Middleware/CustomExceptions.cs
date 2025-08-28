using System.Net;

namespace UserManagementAPI.Middleware;

/// <summary>
/// Custom exception for business logic errors
/// </summary>
public class BusinessException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }

    public BusinessException(string message, int statusCode = 400, string errorCode = "BUSINESS_ERROR") 
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }

    public BusinessException(string message, Exception innerException, int statusCode = 400, string errorCode = "BUSINESS_ERROR") 
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}

/// <summary>
/// Custom exception for validation errors
/// </summary>
public class ValidationException : Exception
{
    public Dictionary<string, List<string>> ValidationErrors { get; }

    public ValidationException(string message) : base(message)
    {
        ValidationErrors = new Dictionary<string, List<string>>();
    }

    public ValidationException(string message, Dictionary<string, List<string>> validationErrors) : base(message)
    {
        ValidationErrors = validationErrors;
    }
}

/// <summary>
/// Custom exception for resource not found errors
/// </summary>
public class NotFoundException : Exception
{
    public string ResourceType { get; }
    public string ResourceId { get; }

    public NotFoundException(string resourceType, string resourceId) 
        : base($"{resourceType} with id '{resourceId}' was not found.")
    {
        ResourceType = resourceType;
        ResourceId = resourceId;
    }

    public NotFoundException(string message) : base(message)
    {
        ResourceType = "Resource";
        ResourceId = "Unknown";
    }
}

/// <summary>
/// Custom exception for conflict errors (e.g., duplicate resources)
/// </summary>
public class ConflictException : Exception
{
    public string ConflictReason { get; }

    public ConflictException(string message, string conflictReason = "Resource already exists") : base(message)
    {
        ConflictReason = conflictReason;
    }
}
