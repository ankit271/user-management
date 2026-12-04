using System.Text.Json.Serialization;

namespace UserManagementApi.DTOs;

/// <summary>
/// Request payload for exchanging credentials for a JWT access token.
/// </summary>
public sealed record LoginRequest
{
    [JsonPropertyName("user_name")]
    public string UserName { get; init; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;
}

/// <summary>
/// Response payload containing an issued JWT bearer token.
/// </summary>
public sealed record TokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; init; } = string.Empty;

    [JsonPropertyName("token_type")]
    public string TokenType { get; init; } = "Bearer";

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; init; }

    [JsonPropertyName("expires_at")]
    public DateTime ExpiresAt { get; init; }
}
