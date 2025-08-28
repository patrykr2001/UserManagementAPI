# Middleware Pipeline Configuration

This document explains the middleware pipeline configuration for the User Management API and the reasoning behind the order.

## Middleware Order (Critical!)

The order of middleware in ASP.NET Core is **very important** because each middleware can:
- Process the request before passing it to the next middleware
- Process the response after receiving it from downstream middleware
- Short-circuit the pipeline by not calling the next middleware

### Current Pipeline Order

1. **GlobalExceptionHandlingMiddleware** - `app.UseGlobalExceptionHandling()`
   - **Position**: First
   - **Purpose**: Catches all unhandled exceptions from any downstream middleware
   - **Why first**: Must wrap all other middleware to catch their exceptions

2. **HTTPS Redirection** - `app.UseHttpsRedirection()`
   - **Position**: Early (after exception handling)
   - **Purpose**: Redirects HTTP requests to HTTPS for security
   - **Why early**: Security measure should happen before processing

3. **HSTS (HTTP Strict Transport Security)** - `app.UseHsts()`
   - **Position**: Production only, after HTTPS redirection
   - **Purpose**: Tells browsers to only use HTTPS
   - **Why here**: After HTTPS redirection but before other processing

4. **Swagger (Development only)**
   - **Position**: Development environment only
   - **Purpose**: API documentation and testing interface
   - **Why here**: Before authentication so docs are publicly accessible

5. **CORS Policy** - `app.UseCors()`
   - **Position**: Before authentication
   - **Purpose**: Handles cross-origin requests
   - **Why before auth**: CORS preflight requests don't include auth headers

6. **AuthenticationMiddleware** - `app.UseTokenAuthentication()`
   - **Position**: After CORS, before authorization
   - **Purpose**: Validates tokens and sets up user context
   - **Why here**: Must validate tokens before checking permissions

7. **Authorization** - `app.UseAuthorization()`
   - **Position**: Immediately after authentication
   - **Purpose**: Uses authenticated user context for permission checks
   - **Why here**: Needs the user context from authentication middleware

8. **RequestLoggingMiddleware** - `app.UseRequestLogging()`
   - **Position**: After authentication
   - **Purpose**: Logs HTTP requests with user context
   - **Why after auth**: Can log authenticated user information

9. **ApiErrorHandlingMiddleware** - `app.UseApiErrorHandling()`
   - **Position**: Before controllers
   - **Purpose**: Handles HTTP status codes not caught by exception middleware
   - **Why here**: Last chance to format error responses before controllers

10. **Controllers** - `app.MapControllers()`
    - **Position**: Last
    - **Purpose**: Route requests to controller actions
    - **Why last**: Final destination for request processing

## Middleware Flow Examples

### Successful Request Flow:
```
Request → Exception → HTTPS → CORS → Auth → Authorization → Logging → ApiError → Controller → Response
```

### Exception During Processing:
```
Request → Exception → HTTPS → CORS → Auth → [Exception occurs] → Exception Middleware handles → Response
```

### Authentication Failure:
```
Request → Exception → HTTPS → CORS → Auth [Fails] → 401 Response (bypasses downstream middleware)
```

### Authorization Failure:
```
Request → Exception → HTTPS → CORS → Auth → Authorization [Fails] → 403 Response
```

## Key Principles

1. **Exception handling first**: Must catch all exceptions from downstream middleware
2. **Security early**: HTTPS, HSTS, CORS before business logic
3. **Authentication before authorization**: Must know who the user is before checking permissions
4. **Logging after authentication**: So user context is available for logging
5. **Controllers last**: Final destination for successful requests

## Environment-Specific Configuration

### Development Environment:
- More permissive CORS (`AllowAll`)
- Swagger UI enabled
- More detailed logging
- Less strict token validation

### Production Environment:
- Strict CORS policy
- HSTS enabled
- Swagger disabled
- Stricter security settings

## Custom Middleware Details

### GlobalExceptionHandlingMiddleware
- Catches unhandled exceptions
- Returns consistent JSON error responses
- Logs errors with correlation IDs
- Provides different detail levels for dev/prod

### AuthenticationMiddleware
- Validates JWT tokens and API keys
- Sets up user context in HttpContext
- Supports public paths (no auth required)
- Returns 401 for authentication failures

### RequestLoggingMiddleware
- Logs all HTTP requests and responses
- Includes timing information
- Logs user context when available
- Structured logging with correlation IDs

### ApiErrorHandlingMiddleware
- Handles HTTP status codes not caught by exceptions
- Provides consistent JSON error responses
- Maps status codes to user-friendly messages

## Testing the Pipeline

Use these endpoints to test the middleware pipeline:

1. **Public endpoint** (no auth): `GET /api/auth/public`
2. **Protected endpoint**: `GET /api/auth/protected` (with auth headers)
3. **Admin endpoint**: `GET /api/auth/admin-only` (requires Admin role)
4. **Health check**: `GET /health` (public path)

## Authentication Examples

### Using API Key:
```bash
curl -H "X-API-Key: dev-api-key-12345" http://localhost:5001/api/auth/protected
```

### Using JWT Token:
```bash
curl -H "Authorization: Bearer <your-jwt-token>" http://localhost:5001/api/auth/protected
```

### No Authentication (should fail):
```bash
curl http://localhost:5001/api/auth/protected
```
