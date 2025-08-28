using System.Net;
using System.Text.Json;
using UserManagementAPI.Models;

namespace UserManagementAPI.Middleware;

/// <summary>
/// Middleware specifically for handling model validation errors and API-specific errors
/// </summary>
public class ApiErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiErrorHandlingMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public ApiErrorHandlingMiddleware(RequestDelegate next, ILogger<ApiErrorHandlingMiddleware> logger, IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        // Handle specific HTTP status codes that might not have been handled by controllers
        await HandleApiErrorsAsync(context);
    }

    private async Task HandleApiErrorsAsync(HttpContext context)
    {
        var correlationId = context.Response.Headers.ContainsKey("X-Correlation-ID") 
            ? context.Response.Headers["X-Correlation-ID"].ToString() 
            : Guid.NewGuid().ToString()[..8];

        // Only handle error status codes that haven't been handled yet
        if (context.Response.HasStarted || context.Response.StatusCode < 400)
            return;

        var response = CreateErrorResponse(context.Response.StatusCode, correlationId, context);

        // Log the error
        _logger.LogWarning("API Error Response | Status: {StatusCode} | Path: {Path} | Method: {Method} | CorrelationId: {CorrelationId}",
            context.Response.StatusCode,
            context.Request.Path,
            context.Request.Method,
            correlationId);

        context.Response.ContentType = "application/json";
        
        if (!context.Response.Headers.ContainsKey("X-Correlation-ID"))
        {
            context.Response.Headers.Append("X-Correlation-ID", correlationId);
        }

        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = _environment.IsDevelopment()
        });

        await context.Response.WriteAsync(jsonResponse);
    }

    private object CreateErrorResponse(int statusCode, string correlationId, HttpContext context)
    {
        var (message, errors) = GetErrorDetails(statusCode);

        var response = new ApiResponse<object>
        {
            Success = false,
            Message = message,
            Data = null,
            Errors = errors
        };

        // Create enhanced error response with metadata
        return new
        {
            response.Success,
            response.Message,
            response.Data,
            response.Errors,
            StatusCode = statusCode,
            CorrelationId = correlationId,
            Timestamp = DateTime.UtcNow,
            Path = context.Request.Path.Value,
            Method = context.Request.Method,
            UserAgent = _environment.IsDevelopment() ? context.Request.Headers.UserAgent.ToString() : null
        };
    }

    private static (string message, List<string> errors) GetErrorDetails(int statusCode)
    {
        return statusCode switch
        {
            400 => ("Bad Request", new List<string> { "The request was invalid or cannot be served." }),
            401 => ("Unauthorized", new List<string> { "Authentication is required and has failed or has not yet been provided." }),
            403 => ("Forbidden", new List<string> { "The request was valid, but the server is refusing action." }),
            404 => ("Not Found", new List<string> { "The requested resource could not be found." }),
            405 => ("Method Not Allowed", new List<string> { "The request method is not supported for the requested resource." }),
            406 => ("Not Acceptable", new List<string> { "The requested resource is capable of generating only content not acceptable." }),
            408 => ("Request Timeout", new List<string> { "The server timed out waiting for the request." }),
            409 => ("Conflict", new List<string> { "The request could not be processed because of conflict in the request." }),
            410 => ("Gone", new List<string> { "The resource requested is no longer available and will not be available again." }),
            413 => ("Payload Too Large", new List<string> { "The request is larger than the server is willing or able to process." }),
            415 => ("Unsupported Media Type", new List<string> { "The request entity has a media type which the server or resource does not support." }),
            422 => ("Unprocessable Entity", new List<string> { "The request was well-formed but was unable to be followed due to semantic errors." }),
            429 => ("Too Many Requests", new List<string> { "The user has sent too many requests in a given amount of time." }),
            500 => ("Internal Server Error", new List<string> { "A generic error message, given when an unexpected condition was encountered." }),
            501 => ("Not Implemented", new List<string> { "The server either does not recognize the request method, or it lacks the ability to fulfill the request." }),
            502 => ("Bad Gateway", new List<string> { "The server was acting as a gateway or proxy and received an invalid response from the upstream server." }),
            503 => ("Service Unavailable", new List<string> { "The server is currently unavailable (because it is overloaded or down for maintenance)." }),
            504 => ("Gateway Timeout", new List<string> { "The server was acting as a gateway or proxy and did not receive a timely response from the upstream server." }),
            _ => ("Unknown Error", new List<string> { $"An unknown error occurred with status code {statusCode}." })
        };
    }
}

/// <summary>
/// Extension method to register the API error handling middleware
/// </summary>
public static class ApiErrorHandlingMiddlewareExtensions
{
    public static IApplicationBuilder UseApiErrorHandling(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<ApiErrorHandlingMiddleware>();
    }
}
