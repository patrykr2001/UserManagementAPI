using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.Json;
using UserManagementAPI.Models;

namespace UserManagementAPI.Middleware;

/// <summary>
/// Action filter to handle model validation errors consistently across all controllers
/// </summary>
public class ModelValidationFilter : ActionFilterAttribute
{
    private readonly ILogger<ModelValidationFilter> _logger;

    public ModelValidationFilter(ILogger<ModelValidationFilter> logger)
    {
        _logger = logger;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var correlationId = context.HttpContext.Response.Headers.ContainsKey("X-Correlation-ID")
                ? context.HttpContext.Response.Headers["X-Correlation-ID"].ToString()
                : Guid.NewGuid().ToString()[..8];

            // Log validation failure
            _logger.LogWarning("Model validation failed | Path: {Path} | Method: {Method} | CorrelationId: {CorrelationId} | Errors: {ErrorCount}",
                context.HttpContext.Request.Path,
                context.HttpContext.Request.Method,
                correlationId,
                context.ModelState.ErrorCount);

            var errors = new List<string>();
            var validationErrors = new Dictionary<string, List<string>>();

            foreach (var modelError in context.ModelState)
            {
                var fieldErrors = new List<string>();
                foreach (var error in modelError.Value.Errors)
                {
                    fieldErrors.Add(error.ErrorMessage);
                    errors.Add($"{modelError.Key}: {error.ErrorMessage}");
                }
                
                if (fieldErrors.Any())
                {
                    validationErrors.Add(modelError.Key, fieldErrors);
                }
            }

            var response = new ApiResponse<ValidationErrorResponse>
            {
                Success = false,
                Message = "Validation failed",
                Data = new ValidationErrorResponse
                {
                    Message = "One or more validation errors occurred",
                    Errors = validationErrors
                },
                Errors = errors
            };

            // Create enhanced response with metadata
            var enhancedResponse = new
            {
                response.Success,
                response.Message,
                response.Data,
                response.Errors,
                StatusCode = 400,
                CorrelationId = correlationId,
                Timestamp = DateTime.UtcNow,
                Path = context.HttpContext.Request.Path.Value,
                Method = context.HttpContext.Request.Method
            };

            context.Result = new BadRequestObjectResult(enhancedResponse);
            
            // Add correlation ID to response headers
            if (!context.HttpContext.Response.Headers.ContainsKey("X-Correlation-ID"))
            {
                context.HttpContext.Response.Headers.Append("X-Correlation-ID", correlationId);
            }
        }
    }
}

/// <summary>
/// Extension methods for registering validation filters
/// </summary>
public static class ValidationFilterExtensions
{
    /// <summary>
    /// Adds model validation filter to MVC options
    /// </summary>
    public static void AddModelValidationFilter(this MvcOptions options, IServiceProvider serviceProvider)
    {
        var logger = serviceProvider.GetRequiredService<ILogger<ModelValidationFilter>>();
        options.Filters.Add(new ModelValidationFilter(logger));
    }
}
