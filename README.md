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

## API Endpoints

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/users` | Create a new user |
| `PUT` | `/api/users/{id}` | Update an existing user by `User_Id` |
| `DELETE` | `/api/users/{id}` | Delete a user by `User_Id` |
| `GET` | `/api/users` | Get all users |
| `GET` | `/api/users/{id}` | Get user details by `User_Id` |
| `GET` | `/api/users/active` | Get all active users (`is_active = true`) |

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
