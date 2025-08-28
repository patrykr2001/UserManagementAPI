# User Management API - CRUD Endpoints Documentation

## 🚀 Overview
The UserManagementAPI provides a complete set of CRUD (Create, Read, Update, Delete) operations for managing users. All endpoints follow RESTful conventions and include comprehensive error handling, validation, and response formatting.

## 📍 Base URL
- **Development**: `http://localhost:5000/api/users`
- **Swagger UI**: `http://localhost:5000` (Interactive API documentation)

## 🔧 API Endpoints

### 1. GET /api/users - Retrieve All Users
**Description**: Retrieves a paginated list of active users with optional search functionality.

**Parameters**:
- `page` (query, optional): Page number (default: 1)
- `pageSize` (query, optional): Items per page (default: 10, max: 100)
- `search` (query, optional): Search term for filtering by name or email

**Response**: 200 OK
```json
{
  "data": [
    {
      "id": 1,
      "name": "John Doe",
      "email": "john.doe@example.com",
      "createdAt": "2025-08-17T10:30:00Z",
      "updatedAt": null,
      "isActive": true
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 3,
  "totalPages": 1,
  "hasNextPage": false,
  "hasPreviousPage": false
}
```

**Example Requests**:
- `GET /api/users` - Get first 10 users
- `GET /api/users?page=2&pageSize=5` - Get page 2 with 5 users per page
- `GET /api/users?search=john` - Search for users containing "john"

---

### 2. GET /api/users/{id} - Retrieve Specific User
**Description**: Retrieves a specific user by their unique ID.

**Parameters**:
- `id` (path, required): The user ID (positive integer)

**Response**: 200 OK
```json
{
  "success": true,
  "message": "User retrieved successfully",
  "data": {
    "id": 1,
    "name": "John Doe",
    "email": "john.doe@example.com",
    "createdAt": "2025-08-17T10:30:00Z",
    "updatedAt": null,
    "isActive": true
  },
  "errors": []
}
```

**Error Responses**:
- `400 Bad Request`: Invalid user ID
- `404 Not Found`: User not found

---

### 3. POST /api/users - Create New User
**Description**: Creates a new user with the provided details.

**Request Body**:
```json
{
  "name": "Jane Smith",
  "email": "jane.smith@example.com"
}
```

**Validation Rules**:
- `name`: Required, 2-100 characters
- `email`: Required, valid email format, max 255 characters
- Email must be unique among active users

**Response**: 201 Created
```json
{
  "success": true,
  "message": "User created successfully",
  "data": {
    "id": 4,
    "name": "Jane Smith",
    "email": "jane.smith@example.com",
    "createdAt": "2025-08-27T14:30:00Z",
    "updatedAt": null,
    "isActive": true
  },
  "errors": []
}
```

**Error Responses**:
- `400 Bad Request`: Validation errors
- `409 Conflict`: Email already exists

---

### 4. PUT /api/users/{id} - Update Existing User
**Description**: Updates all details of an existing user.

**Parameters**:
- `id` (path, required): The user ID to update

**Request Body**:
```json
{
  "name": "John Smith",
  "email": "john.smith@example.com",
  "isActive": true
}
```

**Validation Rules**:
- Same as POST endpoint
- Email uniqueness check excludes current user

**Response**: 200 OK
```json
{
  "success": true,
  "message": "User updated successfully",
  "data": {
    "id": 1,
    "name": "John Smith",
    "email": "john.smith@example.com",
    "createdAt": "2025-08-17T10:30:00Z",
    "updatedAt": "2025-08-27T14:35:00Z",
    "isActive": true
  },
  "errors": []
}
```

**Error Responses**:
- `400 Bad Request`: Invalid ID or validation errors
- `404 Not Found`: User not found
- `409 Conflict`: Email already exists

---

### 5. DELETE /api/users/{id} - Soft Delete User
**Description**: Soft deletes a user by marking them as inactive (preserves data).

**Parameters**:
- `id` (path, required): The user ID to delete

**Response**: 204 No Content

**Error Responses**:
- `400 Bad Request`: Invalid user ID
- `404 Not Found`: User not found

---

### 6. DELETE /api/users/{id}/permanent - Permanent Delete User
**Description**: Permanently removes a user from the system (cannot be undone).

**Parameters**:
- `id` (path, required): The user ID to permanently delete

**Response**: 204 No Content

**Error Responses**:
- `400 Bad Request`: Invalid user ID
- `404 Not Found`: User not found

---

### 7. PATCH /api/users/{id}/restore - Restore Deleted User
**Description**: Restores a soft-deleted user by reactivating their account.

**Parameters**:
- `id` (path, required): The user ID to restore

**Response**: 200 OK
```json
{
  "success": true,
  "message": "User restored successfully",
  "data": {
    "id": 1,
    "name": "John Doe",
    "email": "john.doe@example.com",
    "createdAt": "2025-08-17T10:30:00Z",
    "updatedAt": "2025-08-27T14:40:00Z",
    "isActive": true
  },
  "errors": []
}
```

**Error Responses**:
- `400 Bad Request`: Invalid user ID
- `404 Not Found`: Inactive user not found

---

## 🛡️ Additional Features

### Error Handling
- **Consistent Error Format**: All errors follow the same response structure
- **Validation Errors**: Detailed field-level validation messages
- **HTTP Status Codes**: Proper status codes for different scenarios
- **Logging**: Comprehensive logging for debugging and monitoring

### Data Validation
- **Model Validation**: Automatic validation using Data Annotations
- **Business Rules**: Email uniqueness, ID validation
- **Input Sanitization**: Automatic trimming and formatting

### Response Features
- **Pagination**: Built-in pagination for large datasets
- **Search**: Text search across name and email fields
- **Soft Delete**: Users can be deactivated and restored
- **Timestamps**: Automatic creation and update timestamps

### Security Features
- **CORS**: Cross-origin requests supported
- **Input Validation**: Protection against invalid data
- **Email Normalization**: Consistent email formatting

## 🧪 Testing with Swagger UI

1. Start the application: `dotnet run`
2. Open browser to `http://localhost:5000`
3. Use the interactive Swagger UI to test all endpoints
4. Try different scenarios:
   - Create users with valid/invalid data
   - Search and paginate through users
   - Update user information
   - Delete and restore users

## 📝 Sample Data
The API starts with 3 sample users:
- John Doe (john.doe@example.com)
- Jane Smith (jane.smith@example.com) 
- Bob Johnson (bob.johnson@example.com)

## 🚀 Production Considerations
For production deployment, consider:
- Replace in-memory storage with a database (Entity Framework Core)
- Add authentication and authorization
- Implement rate limiting
- Add caching for better performance
- Set up proper logging and monitoring
- Add unit and integration tests
