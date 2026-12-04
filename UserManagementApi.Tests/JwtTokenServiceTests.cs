using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using UserManagementApi.Auth;
using Xunit;

namespace UserManagementApi.Tests;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void GenerateToken_ProducesSignedJwtWithExpectedClaimsAndExpiry()
    {
        var fixedNow = new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
        var options = Options.Create(new JwtOptions
        {
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            SecretKey = "unit-test-secret-key-at-least-32-bytes!",
            ExpirationMinutes = 30
        });

        var service = new JwtTokenService(options, new FixedTimeProvider(fixedNow));

        var response = service.GenerateToken("alice", "alice@example.com", ["Admin", "Approver"]);

        Assert.Equal("Bearer", response.TokenType);
        Assert.Equal(1800, response.ExpiresIn);
        Assert.Equal(fixedNow.UtcDateTime.AddMinutes(30), response.ExpiresAt);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(response.AccessToken);
        Assert.Equal("TestIssuer", jwt.Issuer);
        Assert.Contains("TestAudience", jwt.Audiences);
        Assert.Equal("alice", jwt.Subject);
        Assert.Equal("alice@example.com", jwt.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Approver");
    }

    [Fact]
    public void GenerateToken_WithShortSecretKey_ThrowsInvalidOperationException()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            SecretKey = "too-short",
            ExpirationMinutes = 30
        });

        var service = new JwtTokenService(options, TimeProvider.System);

        Assert.Throws<InvalidOperationException>(() => service.GenerateToken("alice", null, []));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
