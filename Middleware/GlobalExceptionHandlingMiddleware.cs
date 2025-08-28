using System.Net;
using System.Text.Json;
using UserManagementAPI.Models;

namespace UserManagementAPI.Middleware;

/// <summary>
/// Enhanced global exception handling middleware to catch and handle unhandled exceptions
/// </summary>
public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public GlobalExceptionHandlingMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlingMiddleware> logger, IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Response.Headers.ContainsKey("X-Correlation-ID") 
            ? context.Response.Headers["X-Correlation-ID"].ToString() 
            : Guid.NewGuid().ToString()[..8];

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred | Path: {Path} | Method: {Method} | CorrelationId: {CorrelationId} | User: {User} | IP: {RemoteIP}", 
                context.Request.Path, 
                context.Request.Method, 
                correlationId,
                context.User?.Identity?.Name ?? "Anonymous",
                context.Connection.RemoteIpAddress);
            
            await HandleExceptionAsync(context, ex, correlationId);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception, string correlationId)
    {
        context.Response.ContentType = "application/json";

        // Ensure correlation ID is in response headers
        if (!context.Response.Headers.ContainsKey("X-Correlation-ID"))
        {
            context.Response.Headers.Append("X-Correlation-ID", correlationId);
        }

        var response = new ApiResponse<object>
        {
            Success = false,
            Data = null
        };

        switch (exception)
        {
            case ValidationException validationEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response.Message = "Validation failed.";
                response.Errors.AddRange(validationEx.ValidationErrors.SelectMany(kvp => 
                    kvp.Value.Select(error => $"{kvp.Key}: {error}")));
                break;

            case NotFoundException notFoundEx:
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                response.Message = "Resource not found.";
                response.Errors.Add(notFoundEx.Message);
                break;

            case ConflictException conflictEx:
                context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                response.Message = "Conflict occurred.";
                response.Errors.Add(conflictEx.Message);
                response.Errors.Add($"Reason: {conflictEx.ConflictReason}");
                break;

            case BusinessException businessEx:
                context.Response.StatusCode = businessEx.StatusCode;
                response.Message = "Business rule violation.";
                response.Errors.Add(businessEx.Message);
                if (_environment.IsDevelopment())
                {
                    response.Errors.Add($"Error Code: {businessEx.ErrorCode}");
                }
                break;

            case ArgumentNullException argNullEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response.Message = "Invalid input provided.";
                response.Errors.Add("One or more required fields are missing.");
                if (_environment.IsDevelopment())
                {
                    response.Errors.Add($"Parameter: {argNullEx.ParamName}");
                }
                break;

            case ArgumentException argEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response.Message = "Invalid argument provided.";
                response.Errors.Add(exception.Message);
                if (_environment.IsDevelopment() && !string.IsNullOrEmpty(argEx.ParamName))
                {
                    response.Errors.Add($"Parameter: {argEx.ParamName}");
                }
                break;

            case InvalidOperationException:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response.Message = "Invalid operation.";
                response.Errors.Add(exception.Message);
                break;

            case UnauthorizedAccessException:
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                response.Message = "Access denied.";
                response.Errors.Add("You don't have permission to perform this operation.");
                break;

            case TimeoutException:
                context.Response.StatusCode = (int)HttpStatusCode.RequestTimeout;
                response.Message = "Request timeout.";
                response.Errors.Add("The operation took too long to complete.");
                break;

            case OutOfMemoryException:
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response.Message = "Server is experiencing high load.";
                response.Errors.Add("Please try again later.");
                break;

            case NotImplementedException:
                context.Response.StatusCode = (int)HttpStatusCode.NotImplemented;
                response.Message = "Feature not implemented.";
                response.Errors.Add("This functionality is not yet available.");
                break;

            case TaskCanceledException when exception.InnerException is TimeoutException:
                context.Response.StatusCode = (int)HttpStatusCode.RequestTimeout;
                response.Message = "Request timeout.";
                response.Errors.Add("The request was cancelled due to timeout.");
                break;

            case HttpRequestException httpEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadGateway;
                response.Message = "External service error.";
                response.Errors.Add("An error occurred while communicating with an external service.");
                if (_environment.IsDevelopment())
                {
                    response.Errors.Add(httpEx.Message);
                }
                break;

            default:
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response.Message = "An internal server error occurred.";
                response.Errors.Add("Something went wrong while processing your request.");
                
                // Only include detailed error info in development
                if (_environment.IsDevelopment())
                {
                    response.Errors.Add($"Exception Type: {exception.GetType().Name}");
                    response.Errors.Add($"Message: {exception.Message}");
                    if (exception.InnerException != null)
                    {
                        response.Errors.Add($"Inner Exception: {exception.InnerException.Message}");
                    }
                }
                break;
        }

        // Add correlation ID to the response for client-side tracking
        var errorResponse = new
        {
            response.Success,
            response.Message,
            response.Data,
            response.Errors,
            CorrelationId = correlationId,
            Timestamp = DateTime.UtcNow,
            Path = context.Request.Path.Value,
            Method = context.Request.Method
        };

        var jsonResponse = JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = _environment.IsDevelopment() // Pretty print in development
        });

        await context.Response.WriteAsync(jsonResponse);
    }
}

/// <summary>
/// Extension method to register the global exception handling middleware
/// </summary>
public static class GlobalExceptionHandlingMiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandling(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<GlobalExceptionHandlingMiddleware>();
    }
}
