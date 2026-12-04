using UserManagementApi.DTOs;
using UserManagementApi.Validators;
using Xunit;

namespace UserManagementApi.Tests;

public sealed class UserValidatorsTests
{
    private readonly CreateUserRequestValidator _createValidator = new();
    private readonly UpdateUserRequestValidator _updateValidator = new();
    private readonly LoginRequestValidator _loginValidator = new();

    [Fact]
    public async Task CreateValidator_ValidRequest_ShouldPass()
    {
        var request = new CreateUserRequest
        {
            UserName = "ankit.sharma",
            EmailId = "ankit.sharma@example.com",
            FirstName = "Ankit",
            LastName = null,
            IsActive = true,
            CreatedBy = "system",
            IsAdmin = true,
            Designation = null
        };

        var result = await _createValidator.ValidateAsync(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, false, false, true)]
    public async Task CreateValidator_AtLeastOneRoleSelected_ShouldPass(
        bool isOwner,
        bool isApprover,
        bool isAdmin,
        bool isGuest)
    {
        var request = new CreateUserRequest
        {
            UserName = "role.user",
            EmailId = "role.user@example.com",
            FirstName = "Role",
            CreatedBy = "admin",
            IsBusinessOwner = isOwner,
            IsBusinessApprover = isApprover,
            IsAdmin = isAdmin,
            IsGuestUser = isGuest
        };

        var result = await _createValidator.ValidateAsync(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task CreateValidator_NoRoleSelected_ShouldFail()
    {
        var request = new CreateUserRequest
        {
            UserName = "norole.user",
            EmailId = "norole@example.com",
            FirstName = "NoRole",
            CreatedBy = "admin"
        };

        var result = await _createValidator.ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "role");
    }

    [Fact]
    public async Task CreateValidator_MissingMandatoryFieldsAndInvalidEmail_ShouldFail()
    {
        var request = new CreateUserRequest
        {
            UserName = "",
            EmailId = "not-an-email",
            FirstName = "",
            CreatedBy = "",
            IsGuestUser = true
        };

        var result = await _createValidator.ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateUserRequest.UserName));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateUserRequest.EmailId));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateUserRequest.FirstName));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateUserRequest.CreatedBy));
    }

    [Fact]
    public async Task UpdateValidator_NoRoleOrMissingUpdatedBy_ShouldFail()
    {
        var request = new UpdateUserRequest
        {
            UserName = "john_doe",
            EmailId = "john@example.com",
            FirstName = "John",
            UpdatedBy = ""
        };

        var result = await _updateValidator.ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateUserRequest.UpdatedBy));
        Assert.Contains(result.Errors, e => e.PropertyName == "role");
    }

    [Fact]
    public async Task LoginValidator_ValidRequest_ShouldPass()
    {
        var result = await _loginValidator.ValidateAsync(new LoginRequest
        {
            UserName = "admin",
            Password = "secret"
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task LoginValidator_MissingCredentials_ShouldFail()
    {
        var result = await _loginValidator.ValidateAsync(new LoginRequest
        {
            UserName = "",
            Password = ""
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginRequest.UserName));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginRequest.Password));
    }
}
