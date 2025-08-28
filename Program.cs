using Microsoft.OpenApi.Models;
using UserManagementAPI.Services;
using UserManagementAPI.Middleware;
using UserManagementAPI.Models;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers(options =>
{
    // Add model validation globally
    options.SuppressAsyncSuffixInActionNames = false;
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = false;
    
    // Add model validation filter
    options.Filters.Add<ModelValidationFilter>();
});

// Register custom services
builder.Services.AddScoped<IUserService, UserService>();

// Configure authentication options
builder.Services.Configure<AuthenticationOptions>(
    builder.Configuration.GetSection(AuthenticationOptions.SectionName));

// Register authentication services
builder.Services.AddScoped<ITokenValidationService, TokenValidationService>();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "User Management API",
        Version = "v1.1.0",
        Description = "A comprehensive API for managing users with enhanced validation, error handling, and performance optimizations",
        Contact = new OpenApiContact
        {
            Name = "Developer",
            Email = "developer@example.com"
        },
        License = new OpenApiLicense
        {
            Name = "MIT License",
            Url = new Uri("https://opensource.org/licenses/MIT")
        }
    });

    // Enable XML documentation (if you add XML comments)
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

// Add CORS policy with more specific configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy =>
        {
            policy.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
        
    // Add a more restrictive policy for production
    options.AddPolicy("Production",
        policy =>
        {
            policy.WithOrigins("https://yourdomain.com", "https://api.yourdomain.com")
                   .WithMethods("GET", "POST", "PUT", "DELETE", "PATCH")
                   .WithHeaders("Content-Type", "Authorization")
                   .AllowCredentials();
        });
});

// Add memory caching for performance
builder.Services.AddMemoryCache();

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
if (builder.Environment.IsDevelopment())
{
    builder.Logging.SetMinimumLevel(LogLevel.Information);
}
else
{
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
}

var app = builder.Build();

// Configure the HTTP request pipeline.
// Middleware order is critical - each middleware calls the next one in the pipeline

// 1. Exception handling middleware FIRST - catches all unhandled exceptions from downstream middleware
app.UseGlobalExceptionHandling();

// 2. HTTPS redirection early in pipeline for security
app.UseHttpsRedirection();

// 3. HSTS for production security
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// 4. Development-specific middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "User Management API V1.1.0");
        c.RoutePrefix = string.Empty; // Set Swagger UI at apps root
        c.DisplayRequestDuration();
        c.EnableTryItOutByDefault();
        c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.List);
    });
}

// 5. CORS policy - must be before authentication
if (app.Environment.IsDevelopment())
{
    app.UseCors("AllowAll");
}
else
{
    app.UseCors("Production");
}

// 6. Authentication middleware - validates tokens and sets up user context
app.UseTokenAuthentication();

// 7. Authorization middleware - uses the authenticated user from authentication middleware
app.UseAuthorization();

// 8. Request logging middleware - placed after auth so it can log user information
app.UseRequestLogging();

// 9. API error handling middleware - handles status codes not caught by exception middleware
app.UseApiErrorHandling();

app.MapControllers();

// Add enhanced health check endpoint with more details
app.MapGet("/health", () => new { 
    Status = "Healthy", 
    Timestamp = DateTime.UtcNow,
    Environment = app.Environment.EnvironmentName,
    Version = "1.1.0",
    Uptime = DateTime.UtcNow.Subtract(Process.GetCurrentProcess().StartTime).ToString(@"dd\.hh\:mm\:ss")
})
.WithName("HealthCheck")
.WithTags("Health")
.WithDisplayName("Health Check")
.WithDescription("Returns the health status of the API");

// Add metrics endpoint for monitoring
app.MapGet("/metrics", () => new {
    ProcessId = Environment.ProcessId,
    MachineName = Environment.MachineName,
    WorkingSet = GC.GetTotalMemory(false),
    ProcessorCount = Environment.ProcessorCount,
    OSVersion = Environment.OSVersion.ToString(),
    RuntimeVersion = Environment.Version.ToString()
})
.WithName("Metrics")
.WithTags("Monitoring")
.WithDisplayName("System Metrics")
.WithDescription("Returns system metrics for monitoring");

app.Run();
