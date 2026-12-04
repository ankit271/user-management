using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using UserManagementApi.Auth;
using UserManagementApi.DTOs;
using UserManagementApi.Filters;

namespace UserManagementApi.Endpoints;

/// <summary>
/// Registers Minimal API endpoints for issuing JWT authentication tokens.
/// </summary>
public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/auth")
            .WithTags("Authentication")
            .AllowAnonymous();

        group.MapPost("/token", IssueToken)
            .AddEndpointFilter<ValidationFilter<LoginRequest>>()
            .WithName("IssueToken")
            .WithSummary("Issue a JWT access token")
            .WithDescription("Validates user_name and password and returns a signed JWT bearer token.");

        return group;
    }

    private static Results<Ok<TokenResponse>, ProblemHttpResult> IssueToken(
        LoginRequest request,
        IOptions<AuthOptions> authOptions,
        IJwtTokenService tokenService,
        ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger("AuthEndpoints");
        var userName = request.UserName.Trim();

        var account = authOptions.Value.Users.FirstOrDefault(u =>
            string.Equals(u.UserName.Trim(), userName, StringComparison.OrdinalIgnoreCase));

        if (account is null || !VerifyPassword(request.Password, account.Password))
        {
            logger.LogWarning("Authentication failed for user_name {UserName}", userName);
            return TypedResults.Problem(
                title: "Invalid credentials",
                detail: "The provided user_name or password is incorrect.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var token = tokenService.GenerateToken(account.UserName, account.EmailId, account.Roles);
        logger.LogInformation("Issued JWT access token for {UserName}", account.UserName);

        return TypedResults.Ok(token);
    }

    private static bool VerifyPassword(string providedPassword, string configuredPassword)
    {
        if (string.IsNullOrEmpty(configuredPassword))
        {
            return false;
        }

        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedPassword));
        var configuredHash = SHA256.HashData(Encoding.UTF8.GetBytes(configuredPassword));
        return CryptographicOperations.FixedTimeEquals(providedHash, configuredHash);
    }
}
