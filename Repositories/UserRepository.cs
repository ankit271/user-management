using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using UserManagementApi.Data;
using UserManagementApi.DTOs;
using UserManagementApi.Models;

namespace UserManagementApi.Repositories;

/// <summary>
/// Dapper-backed SQL Server stored-procedure repository for dbo.Users.
/// </summary>
public sealed class UserRepository(
    IDbConnectionFactory connectionFactory,
    ILogger<UserRepository> logger) : IUserRepository
{
    private const int DuplicateUserNameErrorNumber = 50001;
    private const int DuplicateEmailErrorNumber = 50002;

    private static class ProcedureNames
    {
        public const string Create = "dbo.usp_Users_Create";
        public const string Update = "dbo.usp_Users_Update";
        public const string Delete = "dbo.usp_Users_Delete";
        public const string GetAll = "dbo.usp_Users_GetAll";
        public const string GetById = "dbo.usp_Users_GetById";
        public const string GetActive = "dbo.usp_Users_GetActive";
    }

    public async Task<User> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var userName = request.UserName.Trim();
        var emailId = request.EmailId.Trim();

        using var connection = connectionFactory.CreateConnection();

        try
        {
            var command = new CommandDefinition(
                ProcedureNames.Create,
                new
                {
                    UserName = userName,
                    EmailId = emailId,
                    FirstName = request.FirstName.Trim(),
                    LastName = NormalizeOptional(request.LastName),
                    request.IsActive,
                    CreatedBy = request.CreatedBy.Trim(),
                    request.IsBusinessOwner,
                    request.IsBusinessApprover,
                    request.IsAdmin,
                    request.IsGuestUser,
                    Designation = NormalizeOptional(request.Designation)
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken);

            var created = await connection.QuerySingleAsync<User>(command);
            logger.LogInformation("Created user {UserId} ({UserName}) by {CreatedBy}", created.UserId, created.UserName, created.CreatedBy);
            return created;
        }
        catch (SqlException ex) when (IsDuplicateUserError(ex))
        {
            throw MapDuplicateException(ex, userName, emailId);
        }
    }

    public async Task<User?> UpdateAsync(int userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var userName = request.UserName.Trim();
        var emailId = request.EmailId.Trim();

        using var connection = connectionFactory.CreateConnection();

        try
        {
            var command = new CommandDefinition(
                ProcedureNames.Update,
                new
                {
                    UserId = userId,
                    UserName = userName,
                    EmailId = emailId,
                    FirstName = request.FirstName.Trim(),
                    LastName = NormalizeOptional(request.LastName),
                    request.IsActive,
                    UpdatedBy = request.UpdatedBy.Trim(),
                    request.IsBusinessOwner,
                    request.IsBusinessApprover,
                    request.IsAdmin,
                    request.IsGuestUser,
                    Designation = NormalizeOptional(request.Designation)
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken);

            var updated = await connection.QuerySingleOrDefaultAsync<User>(command);
            if (updated is not null)
            {
                logger.LogInformation("Updated user {UserId} ({UserName}) by {UpdatedBy}", updated.UserId, updated.UserName, updated.UpdatedBy);
            }

            return updated;
        }
        catch (SqlException ex) when (IsDuplicateUserError(ex))
        {
            throw MapDuplicateException(ex, userName, emailId);
        }
    }

    public async Task<bool> DeleteAsync(int userId, CancellationToken cancellationToken = default)
    {
        using var connection = connectionFactory.CreateConnection();
        var affected = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                ProcedureNames.Delete,
                new { UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

        if (affected > 0)
        {
            logger.LogInformation("Deleted user {UserId}", userId);
            return true;
        }

        return false;
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        using var connection = connectionFactory.CreateConnection();
        var users = await connection.QueryAsync<User>(
            new CommandDefinition(
                ProcedureNames.GetAll,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

        return users.AsList();
    }

    public async Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        using var connection = connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<User>(
            new CommandDefinition(
                ProcedureNames.GetById,
                new { UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<User>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        using var connection = connectionFactory.CreateConnection();
        var users = await connection.QueryAsync<User>(
            new CommandDefinition(
                ProcedureNames.GetActive,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

        return users.AsList();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsDuplicateUserError(SqlException ex) =>
        ex.Number is DuplicateUserNameErrorNumber or DuplicateEmailErrorNumber or 2601 or 2627;

    private DuplicateUserFieldException MapDuplicateException(SqlException ex, string userName, string emailId)
    {
        if (ex.Number == DuplicateUserNameErrorNumber)
        {
            logger.LogWarning("Duplicate user_name rejected: {UserName}", userName);
            return new DuplicateUserFieldException("user_name", $"A user with user_name '{userName}' already exists.", ex);
        }

        if (ex.Number == DuplicateEmailErrorNumber)
        {
            logger.LogWarning("Duplicate email_id rejected: {EmailId}", emailId);
            return new DuplicateUserFieldException("email_id", $"A user with email_id '{emailId}' already exists.", ex);
        }

        var field = ex.Message.Contains("email_id", StringComparison.OrdinalIgnoreCase)
            ? "email_id"
            : "user_name";

        logger.LogWarning(ex, "SQL Server unique constraint violation for {Field}", field);
        return new DuplicateUserFieldException(field, $"A user with the same {field} already exists.", ex);
    }
}
