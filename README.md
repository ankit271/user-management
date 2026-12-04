# User Management Minimal Web API (ASP.NET Core 10 + Dapper + SQL Server)

A minimal Web API built with **ASP.NET Core 10**, **Dapper**, **SQL Server**, **FluentValidation**, and **Serilog**.

## Database Setup

Run the SQL scripts in order against your SQL Server or LocalDB instance:
1. [`Database/01_CreateUsersTable.sql`](Database/01_CreateUsersTable.sql) to create `UserManagementDb` and `dbo.Users`.
2. [`Database/02_CreateUserStoredProcedures.sql`](Database/02_CreateUserStoredProcedures.sql) to create the stored procedures used by `UserRepository`.

Update `ConnectionStrings:DefaultConnection` in [`appsettings.json`](appsettings.json) if you are using a named SQL Server instance instead of `(localdb)\MSSQLLocalDB`.

## User Schema & Validation Rules

| Field | Type | Rules |
|---|---|---|
| `User_Id` | `int` | Primary Key (`IDENTITY(1,1)`) |
| `user_name` | `string` | Mandatory, unique, max 100 chars |
| `email_id` | `string` | Mandatory, unique, valid email, max 255 chars |
| `firstname` | `string` | Mandatory, max 100 chars |
| `lastname` | `string?` | Optional, max 100 chars |
| `is_active` | `bool` | Active status flag (default `true`) |
| `create_on` | `DateTime` | UTC timestamp set automatically on create |
| `created_by` | `string` | Mandatory on create, max 100 chars |
| `updated_on` | `DateTime?` | UTC timestamp set automatically on update |
| `updated_by` | `string?` | Mandatory on update, max 100 chars |
| `is_business_owner` | `bool` | Role flag |
| `is_business_approver` | `bool` | Role flag |
| `is_admin` | `bool` | Role flag |
| `is_guest_user` | `bool` | Role flag |
| `designation` | `string?` | Optional, max 150 chars |

- **Minimum One Role Rule**: At least one of `is_business_owner`, `is_business_approver`, `is_admin`, or `is_guest_user` must be `true` (enforced via FluentValidation and a SQL `CHECK` constraint).

## Authentication (JWT)

All `/api/users` endpoints require a valid JWT bearer token (`Authorization: Bearer <token>`).

1. Configure `Jwt:SecretKey` (at least 32 bytes), `Jwt:Issuer`, `Jwt:Audience`, and `Auth:Users` via environment variables, user secrets, or [`appsettings.Development.json`](appsettings.Development.json) for local development.
2. Request a token from `POST /api/auth/token`:

```json
{
  "user_name": "admin",
  "password": "DevAdmin@Password123!"
}
```

## API Endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| `POST` | `/api/auth/token` | Anonymous | Exchange credentials for a JWT access token |
| `POST` | `/api/users` | Bearer JWT | Create a new user |
| `PUT` | `/api/users/{id}` | Bearer JWT | Update an existing user by `User_Id` |
| `DELETE` | `/api/users/{id}` | Bearer JWT | Delete a user by `User_Id` |
| `GET` | `/api/users` | Bearer JWT | Get all users |
| `GET` | `/api/users/{id}` | Bearer JWT | Get user details by `User_Id` |
| `GET` | `/api/users/active` | Bearer JWT | Get all active users (`is_active = true`) |

In Development mode, OpenAPI JSON is exposed at `/openapi/v1.json` and the interactive Scalar API UI is available at `/scalar/v1`.

## Logging

Serilog is configured in [`Program.cs`](Program.cs) and [`appsettings.json`](appsettings.json) to write structured logs to:
- Console output
- Daily rolling files at `Logs/user-management-YYYYMMDD.log` (retained for 30 days)

## Run & Test

```powershell
dotnet restore
dotnet test UserManagementApi.Tests\UserManagementApi.Tests.csproj
dotnet run
```
