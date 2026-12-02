namespace UserManagementApi.Models;

/// <summary>
/// Represents a user entity mapped to dbo.Users in SQL Server.
/// </summary>
public sealed class User
{
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string EmailId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreateOn { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsBusinessOwner { get; set; }
    public bool IsBusinessApprover { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsGuestUser { get; set; }
    public string? Designation { get; set; }
}
