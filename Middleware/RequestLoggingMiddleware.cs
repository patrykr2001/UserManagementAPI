using System.Diagnostics;
using System.Text;

namespace UserManagementAPI.Middleware;

/// <summary>
/// Middleware for logging HTTP requests and responses with structured logging
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Start timing the request
        var stopwatch = Stopwatch.StartNew();
        var startTime = DateTime.UtcNow;
        var correlationId = Guid.NewGuid().ToString()[..8]; // Short correlation ID for this request

        // Add correlation ID to response headers for debugging
        context.Response.Headers.Append("X-Correlation-ID", correlationId);

        // Log the incoming request with structured logging
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["RequestMethod"] = context.Request.Method,
            ["RequestPath"] = context.Request.Path.Value ?? string.Empty,
            ["QueryString"] = context.Request.QueryString.Value ?? string.Empty,
            ["UserAgent"] = context.Request.Headers.UserAgent.ToString(),
            ["RemoteIpAddress"] = context.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
        }))
        {
            _logger.LogInformation("HTTP {Method} {Path}{QueryString} started | CorrelationId: {CorrelationId} | IP: {RemoteIP} | UserAgent: {UserAgent}",
                context.Request.Method,
                context.Request.Path,
                context.Request.QueryString,
                correlationId,
                context.Connection.RemoteIpAddress,
                GetUserAgentInfo(context.Request.Headers.UserAgent.ToString()));

            try
            {
                // Continue to the next middleware
                await _next(context);
            }
            finally
            {
                // Stop timing and log the response
                stopwatch.Stop();
                var duration = stopwatch.ElapsedMilliseconds;

                var logLevel = GetLogLevel(context.Response.StatusCode);
                
                _logger.Log(logLevel, 
                    "HTTP {Method} {Path}{QueryString} completed | Status: {StatusCode} ({StatusText}) | Duration: {Duration}ms | CorrelationId: {CorrelationId}",
                    context.Request.Method,
                    context.Request.Path,
                    context.Request.QueryString,
                    context.Response.StatusCode,
                    GetStatusCodeDescription(context.Response.StatusCode),
                    duration,
                    correlationId);

                // Log performance warning for slow requests
                if (duration > 1000) // More than 1 second
                {
                    _logger.LogWarning("Slow request detected | {Method} {Path} took {Duration}ms | CorrelationId: {CorrelationId}",
                        context.Request.Method,
                        context.Request.Path,
                        duration,
                        correlationId);
                }
            }
        }
    }

    private static LogLevel GetLogLevel(int statusCode)
    {
        return statusCode switch
        {
            >= 500 => LogLevel.Error,
            >= 400 => LogLevel.Warning,
            _ => LogLevel.Information
        };
    }

    private static string GetStatusCodeDescription(int statusCode)
    {
        return statusCode switch
        {
            200 => "OK",
            201 => "Created",
            204 => "No Content",
            400 => "Bad Request",
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            405 => "Method Not Allowed",
            409 => "Conflict",
            422 => "Unprocessable Entity",
            500 => "Internal Server Error",
            502 => "Bad Gateway",
            503 => "Service Unavailable",
            _ => "Unknown"
        };
    }

    private static string GetUserAgentInfo(string userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
            return "Unknown";

        // Extract basic browser/client info
        if (userAgent.Contains("Postman"))
            return "Postman";
        if (userAgent.Contains("curl"))
            return "curl";
        if (userAgent.Contains("Chrome"))
            return "Chrome";
        if (userAgent.Contains("Firefox"))
            return "Firefox";
        if (userAgent.Contains("Safari"))
            return "Safari";
        if (userAgent.Contains("Edge"))
            return "Edge";

        return userAgent.Length > 50 ? userAgent[..50] + "..." : userAgent;
    }
}

/// <summary>
/// Extension method to register the RequestLoggingMiddleware
/// </summary>
public static class RequestLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RequestLoggingMiddleware>();
    }
}
