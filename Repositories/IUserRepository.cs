using UserManagementApi.DTOs;
using UserManagementApi.Models;

namespace UserManagementApi.Repositories;

/// <summary>
/// Exception raised when a unique constraint on user_name or email_id is violated.
/// </summary>
public sealed class DuplicateUserFieldException : Exception
{
    public string FieldName { get; }

    public DuplicateUserFieldException(string fieldName, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        FieldName = fieldName;
    }
}

/// <summary>
/// Repository contract for managing users with Dapper and SQL Server.
/// </summary>
public interface IUserRepository
{
    Task<User> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<User?> UpdateAsync(int userId, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetActiveAsync(CancellationToken cancellationToken = default);
}
