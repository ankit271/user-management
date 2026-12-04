using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using UserManagementApi.DTOs;

namespace UserManagementApi.Auth;

/// <summary>
/// Issues signed JWT access tokens for authenticated callers.
/// </summary>
public interface IJwtTokenService
{
    TokenResponse GenerateToken(string userName, string? emailId, IEnumerable<string> roles);
}

/// <summary>
/// Validates <see cref="JwtOptions"/> configuration on application startup.
/// </summary>
public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var errors = JwtTokenService.GetValidationErrors(options);
        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }
}

/// <summary>
/// Default HMAC-SHA256 JWT token generator backed by <see cref="JwtOptions"/>.
/// </summary>
public sealed class JwtTokenService(
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider) : IJwtTokenService
{
    private readonly JwtOptions _options = jwtOptions.Value;
    private readonly JsonWebTokenHandler _tokenHandler = new();

    public TokenResponse GenerateToken(string userName, string? emailId, IEnumerable<string> roles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        ValidateJwtOptions(_options);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(_options.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userName),
            new(ClaimTypes.Name, userName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrWhiteSpace(emailId))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, emailId));
        }

        foreach (var role in roles.Where(r => !string.IsNullOrWhiteSpace(r)))
        {
            claims.Add(new Claim(ClaimTypes.Role, role.Trim()));
        }

        var keyBytes = Encoding.UTF8.GetBytes(_options.SecretKey);
        var signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(keyBytes),
            SecurityAlgorithms.HmacSha256);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = signingCredentials
        };

        var accessToken = _tokenHandler.CreateToken(descriptor);

        return new TokenResponse
        {
            AccessToken = accessToken,
            TokenType = "Bearer",
            ExpiresIn = _options.ExpirationMinutes * 60,
            ExpiresAt = expiresAt
        };
    }

    internal static void ValidateJwtOptions(JwtOptions options)
    {
        var errors = GetValidationErrors(options);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", errors));
        }
    }

    internal static List<string> GetValidationErrors(JwtOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            errors.Add("Configuration 'Jwt:Issuer' must be provided.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            errors.Add("Configuration 'Jwt:Audience' must be provided.");
        }

        if (string.IsNullOrWhiteSpace(options.SecretKey) || Encoding.UTF8.GetByteCount(options.SecretKey) < 32)
        {
            errors.Add("Configuration 'Jwt:SecretKey' must be at least 32 bytes long.");
        }

        if (options.ExpirationMinutes <= 0)
        {
            errors.Add("Configuration 'Jwt:ExpirationMinutes' must be greater than zero.");
        }

        return errors;
    }
}
