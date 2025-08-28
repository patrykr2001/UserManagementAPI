# UserManagementAPI

A comprehensive ASP.NET Core Web API for managing users built with .NET 8.

## Features

- **RESTful API**: Complete CRUD operations for user management
- **Swagger Documentation**: Interactive API documentation and testing
- **Logging**: Built-in logging with configurable log levels
- **CORS Support**: Cross-Origin Resource Sharing enabled
- **Health Checks**: Built-in health check endpoint
- **Validation**: Input validation using Data Annotations
- **Error Handling**: Structured error responses

## Project Structure

```
UserManagementAPI/
├── Controllers/
│   └── UsersController.cs      # User management endpoints
├── Models/
│   └── User.cs                 # User data model
├── Properties/
│   └── launchSettings.json     # Development server settings
├── appsettings.json            # Application configuration
├── appsettings.Development.json # Development environment settings
├── Program.cs                  # Application entry point and configuration
├── UserManagementAPI.csproj    # Project file
└── README.md                   # This file
```

## Getting Started

### Prerequisites

- .NET 8.0 SDK or later
- Visual Studio 2022 or Visual Studio Code

### Running the Application

1. Clone the repository or extract the project files
2. Navigate to the project directory:
   ```bash
   cd UserManagementAPI
   ```
3. Restore dependencies:
   ```bash
   dotnet restore
   ```
4. Run the application:
   ```bash
   dotnet run
   ```
5. Open your browser and navigate to `https://localhost:7042` to see the Swagger UI

## API Endpoints

### Users

- `GET /api/users` - Get all users
- `GET /api/users/{id}` - Get user by ID
- `POST /api/users` - Create a new user
- `PUT /api/users/{id}` - Update an existing user
- `DELETE /api/users/{id}` - Delete a user

### Health Check

- `GET /health` - Check application health status

## Sample Requests

### Create User
```json
POST /api/users
{
  "name": "John Doe",
  "email": "john.doe@example.com"
}
```

### Update User
```json
PUT /api/users/1
{
  "name": "John Smith",
  "email": "john.smith@example.com"
}
```

## Configuration

The application can be configured through `appsettings.json`:

- **Logging**: Configure log levels
- **ConnectionStrings**: Database connection settings
- **ApiSettings**: API metadata and settings

## Development

### Adding New Features

1. Add new models in the `Models/` directory
2. Create controllers in the `Controllers/` directory
3. Configure services in `Program.cs`
4. Update documentation in this README

### Testing

Use the built-in Swagger UI at the root URL to test API endpoints interactively.

## Built With

- **ASP.NET Core 8.0** - Web framework
- **Swagger/OpenAPI** - API documentation
- **Serilog** - Structured logging (can be added)
- **Entity Framework Core** - ORM (can be added for database operations)

## License

This project is licensed under the MIT License.
