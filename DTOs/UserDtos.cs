using System.Text.Json.Serialization;
using UserManagementApi.Models;

namespace UserManagementApi.DTOs;

/// <summary>
/// Shared contract for user fields validated across create and update operations.
/// </summary>
public interface IUserRequest
{
    string UserName { get; }
    string EmailId { get; }
    string FirstName { get; }
    string? LastName { get; }
    bool IsActive { get; }
    bool IsBusinessOwner { get; }
    bool IsBusinessApprover { get; }
    bool IsAdmin { get; }
    bool IsGuestUser { get; }
    string? Designation { get; }
}

/// <summary>
/// Request payload for creating a new user.
/// </summary>
public sealed record CreateUserRequest : IUserRequest
{
    [JsonPropertyName("user_name")]
    public string UserName { get; init; } = string.Empty;

    [JsonPropertyName("email_id")]
    public string EmailId { get; init; } = string.Empty;

    [JsonPropertyName("firstname")]
    public string FirstName { get; init; } = string.Empty;

    [JsonPropertyName("lastname")]
    public string? LastName { get; init; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; init; } = true;

    [JsonPropertyName("created_by")]
    public string CreatedBy { get; init; } = string.Empty;

    [JsonPropertyName("is_business_owner")]
    public bool IsBusinessOwner { get; init; }

    [JsonPropertyName("is_business_approver")]
    public bool IsBusinessApprover { get; init; }

    [JsonPropertyName("is_admin")]
    public bool IsAdmin { get; init; }

    [JsonPropertyName("is_guest_user")]
    public bool IsGuestUser { get; init; }

    [JsonPropertyName("designation")]
    public string? Designation { get; init; }
}

/// <summary>
/// Request payload for updating an existing user.
/// </summary>
public sealed record UpdateUserRequest : IUserRequest
{
    [JsonPropertyName("user_name")]
    public string UserName { get; init; } = string.Empty;

    [JsonPropertyName("email_id")]
    public string EmailId { get; init; } = string.Empty;

    [JsonPropertyName("firstname")]
    public string FirstName { get; init; } = string.Empty;

    [JsonPropertyName("lastname")]
    public string? LastName { get; init; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; init; } = true;

    [JsonPropertyName("updated_by")]
    public string UpdatedBy { get; init; } = string.Empty;

    [JsonPropertyName("is_business_owner")]
    public bool IsBusinessOwner { get; init; }

    [JsonPropertyName("is_business_approver")]
    public bool IsBusinessApprover { get; init; }

    [JsonPropertyName("is_admin")]
    public bool IsAdmin { get; init; }

    [JsonPropertyName("is_guest_user")]
    public bool IsGuestUser { get; init; }

    [JsonPropertyName("designation")]
    public string? Designation { get; init; }
}

/// <summary>
/// Response payload representing a user record.
/// </summary>
public sealed record UserResponse
{
    [JsonPropertyName("User_Id")]
    public int UserId { get; init; }

    [JsonPropertyName("user_name")]
    public string UserName { get; init; } = string.Empty;

    [JsonPropertyName("email_id")]
    public string EmailId { get; init; } = string.Empty;

    [JsonPropertyName("firstname")]
    public string FirstName { get; init; } = string.Empty;

    [JsonPropertyName("lastname")]
    public string? LastName { get; init; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; init; }

    [JsonPropertyName("create_on")]
    public DateTime CreateOn { get; init; }

    [JsonPropertyName("created_by")]
    public string CreatedBy { get; init; } = string.Empty;

    [JsonPropertyName("updated_on")]
    public DateTime? UpdatedOn { get; init; }

    [JsonPropertyName("updated_by")]
    public string? UpdatedBy { get; init; }

    [JsonPropertyName("is_business_owner")]
    public bool IsBusinessOwner { get; init; }

    [JsonPropertyName("is_business_approver")]
    public bool IsBusinessApprover { get; init; }

    [JsonPropertyName("is_admin")]
    public bool IsAdmin { get; init; }

    [JsonPropertyName("is_guest_user")]
    public bool IsGuestUser { get; init; }

    [JsonPropertyName("designation")]
    public string? Designation { get; init; }

    public static UserResponse FromEntity(User user) => new()
    {
        UserId = user.UserId,
        UserName = user.UserName,
        EmailId = user.EmailId,
        FirstName = user.FirstName,
        LastName = user.LastName,
        IsActive = user.IsActive,
        CreateOn = user.CreateOn,
        CreatedBy = user.CreatedBy,
        UpdatedOn = user.UpdatedOn,
        UpdatedBy = user.UpdatedBy,
        IsBusinessOwner = user.IsBusinessOwner,
        IsBusinessApprover = user.IsBusinessApprover,
        IsAdmin = user.IsAdmin,
        IsGuestUser = user.IsGuestUser,
        Designation = user.Designation
    };
}
