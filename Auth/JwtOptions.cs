namespace UserManagementApi.Auth;

/// <summary>
/// Configuration settings for JWT issuance and validation.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SecretKey { get; init; } = string.Empty;
    public int ExpirationMinutes { get; init; } = 60;
}

/// <summary>
/// Configuration settings for configured API authentication accounts.
/// </summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public List<AuthUserAccount> Users { get; init; } = [];
}

/// <summary>
/// Represents a configured account allowed to request a JWT access token.
/// </summary>
public sealed class AuthUserAccount
{
    public string UserName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string? EmailId { get; init; }
    public string[] Roles { get; init; } = [];
}
