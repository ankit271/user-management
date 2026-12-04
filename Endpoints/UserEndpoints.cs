using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UserManagementApi.DTOs;
using UserManagementApi.Filters;
using UserManagementApi.Repositories;

namespace UserManagementApi.Endpoints;

/// <summary>
/// Registers Minimal API endpoints for User CRUD and active user queries.
/// </summary>
public static class UserEndpoints
{
    public static RouteGroupBuilder MapUserEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization();

        group.MapGet("/", GetAllUsers)
            .WithName("GetAllUsers")
            .WithSummary("Get all users")
            .WithDescription("Retrieves all users ordered by User_Id.");

        group.MapGet("/active", GetActiveUsers)
            .WithName("GetActiveUsers")
            .WithSummary("Get active users")
            .WithDescription("Retrieves all users where is_active is true.");

        group.MapGet("/{id:int}", GetUserById)
            .WithName("GetUserById")
            .WithSummary("Get user details by User_Id")
            .WithDescription("Retrieves detailed information for a specific user by User_Id.");

        group.MapPost("/", CreateUser)
            .AddEndpointFilter<ValidationFilter<CreateUserRequest>>()
            .WithName("CreateUser")
            .WithSummary("Create a new user")
            .WithDescription("Creates a new user after validating required fields, role selection, and unique user_name/email_id.");

        group.MapPut("/{id:int}", UpdateUser)
            .AddEndpointFilter<ValidationFilter<UpdateUserRequest>>()
            .WithName("UpdateUser")
            .WithSummary("Update an existing user")
            .WithDescription("Updates an existing user by User_Id after validating fields, role selection, and unique user_name/email_id.");

        group.MapDelete("/{id:int}", DeleteUser)
            .WithName("DeleteUser")
            .WithSummary("Delete a user")
            .WithDescription("Deletes a user record by User_Id.");

        return group;
    }

    private static async Task<Ok<IReadOnlyList<UserResponse>>> GetAllUsers(
        IUserRepository repository,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("UserEndpoints");
        var users = await repository.GetAllAsync(cancellationToken);
        var response = users.Select(UserResponse.FromEntity).ToList();

        logger.LogInformation("Retrieved {Count} users", response.Count);
        return TypedResults.Ok<IReadOnlyList<UserResponse>>(response);
    }

    private static async Task<Ok<IReadOnlyList<UserResponse>>> GetActiveUsers(
        IUserRepository repository,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("UserEndpoints");
        var users = await repository.GetActiveAsync(cancellationToken);
        var response = users.Select(UserResponse.FromEntity).ToList();

        logger.LogInformation("Retrieved {Count} active users", response.Count);
        return TypedResults.Ok<IReadOnlyList<UserResponse>>(response);
    }

    private static async Task<Results<Ok<UserResponse>, NotFound<ProblemDetails>, BadRequest<ProblemDetails>>> GetUserById(
        int id,
        IUserRepository repository,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("UserEndpoints");
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var user = await repository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            logger.LogInformation("User {UserId} not found", id);
            return UserNotFoundProblem(id);
        }

        return TypedResults.Ok(UserResponse.FromEntity(user));
    }

    private static async Task<Results<Created<UserResponse>, Conflict<ProblemDetails>>> CreateUser(
        CreateUserRequest request,
        IUserRepository repository,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await repository.CreateAsync(request, cancellationToken);
            var response = UserResponse.FromEntity(created);
            return TypedResults.Created($"/api/users/{response.UserId}", response);
        }
        catch (DuplicateUserFieldException ex)
        {
            return DuplicateConflictProblem(ex);
        }
    }

    private static async Task<Results<Ok<UserResponse>, NotFound<ProblemDetails>, Conflict<ProblemDetails>, BadRequest<ProblemDetails>>> UpdateUser(
        int id,
        UpdateUserRequest request,
        IUserRepository repository,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("UserEndpoints");
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        try
        {
            var updated = await repository.UpdateAsync(id, request, cancellationToken);
            if (updated is null)
            {
                logger.LogInformation("Cannot update; user {UserId} not found", id);
                return UserNotFoundProblem(id);
            }

            return TypedResults.Ok(UserResponse.FromEntity(updated));
        }
        catch (DuplicateUserFieldException ex)
        {
            return DuplicateConflictProblem(ex);
        }
    }

    private static async Task<Results<NoContent, NotFound<ProblemDetails>, BadRequest<ProblemDetails>>> DeleteUser(
        int id,
        IUserRepository repository,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("UserEndpoints");
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var deleted = await repository.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            logger.LogInformation("Cannot delete; user {UserId} not found", id);
            return UserNotFoundProblem(id);
        }

        return TypedResults.NoContent();
    }

    private static BadRequest<ProblemDetails> InvalidIdProblem(int id) =>
        TypedResults.BadRequest(new ProblemDetails
        {
            Title = "Invalid User_Id",
            Detail = $"User_Id '{id}' must be a positive integer.",
            Status = StatusCodes.Status400BadRequest
        });

    private static NotFound<ProblemDetails> UserNotFoundProblem(int id) =>
        TypedResults.NotFound(new ProblemDetails
        {
            Title = "User not found",
            Detail = $"User with User_Id {id} was not found.",
            Status = StatusCodes.Status404NotFound
        });

    private static Conflict<ProblemDetails> DuplicateConflictProblem(DuplicateUserFieldException ex) =>
        TypedResults.Conflict(new ProblemDetails
        {
            Title = "Duplicate user field",
            Detail = ex.Message,
            Status = StatusCodes.Status409Conflict,
            Extensions = { ["field"] = ex.FieldName }
        });
}
