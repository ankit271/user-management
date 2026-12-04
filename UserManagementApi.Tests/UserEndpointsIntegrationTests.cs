using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UserManagementApi.DTOs;
using UserManagementApi.Models;
using UserManagementApi.Repositories;
using Xunit;

namespace UserManagementApi.Tests;

public sealed class UserEndpointsIntegrationTests : IClassFixture<UserApiFactory>
{
    private readonly HttpClient _client;
    private readonly UserApiFactory _factory;

    public UserEndpointsIntegrationTests(UserApiFactory factory)
    {
        _factory = factory;
        _factory.ResetStore();
        _client = factory.CreateClient();
    }

    private async Task AuthorizeClientAsync(HttpClient client)
    {
        var tokenResponse = await client.PostAsJsonAsync("/api/auth/token", new LoginRequest
        {
            UserName = UserApiFactory.TestUserName,
            Password = UserApiFactory.TestPassword
        });
        tokenResponse.EnsureSuccessStatusCode();

        var token = await tokenResponse.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotNull(token);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
    }

    [Fact]
    public async Task FullUserLifecycle_CreateGetAllActiveUpdateDelete_WorksEndToEnd()
    {
        await AuthorizeClientAsync(_client);

        // 1. Create active user
        var createActive = new CreateUserRequest
        {
            UserName = "alice.smith",
            EmailId = "alice@example.com",
            FirstName = "Alice",
            LastName = "Smith",
            IsActive = true,
            CreatedBy = "admin",
            IsBusinessOwner = true,
            Designation = "Product Lead"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/users", createActive);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdJson = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var createdId = createdJson.GetProperty("User_Id").GetInt32();
        Assert.True(createdId > 0);
        Assert.Equal("alice.smith", createdJson.GetProperty("user_name").GetString());
        Assert.Equal("alice@example.com", createdJson.GetProperty("email_id").GetString());
        Assert.Equal("Alice", createdJson.GetProperty("firstname").GetString());
        Assert.True(createdJson.GetProperty("is_active").GetBoolean());
        Assert.True(createdJson.GetProperty("is_business_owner").GetBoolean());

        // 2. Create inactive user (optional lastname & designation omitted)
        var createInactive = new CreateUserRequest
        {
            UserName = "bob.guest",
            EmailId = "bob@example.com",
            FirstName = "Bob",
            IsActive = false,
            CreatedBy = "admin",
            IsGuestUser = true
        };

        var createInactiveResponse = await _client.PostAsJsonAsync("/api/users", createInactive);
        Assert.Equal(HttpStatusCode.Created, createInactiveResponse.StatusCode);

        // 3. Get all users (should return 2)
        var allUsers = await _client.GetFromJsonAsync<List<UserResponse>>("/api/users");
        Assert.NotNull(allUsers);
        Assert.Equal(2, allUsers.Count);

        // 4. Get active users (should return only Alice)
        var activeUsers = await _client.GetFromJsonAsync<List<UserResponse>>("/api/users/active");
        Assert.NotNull(activeUsers);
        Assert.Single(activeUsers);
        Assert.Equal("alice.smith", activeUsers[0].UserName);

        // 5. Get user details by User_Id
        var fetchedUser = await _client.GetFromJsonAsync<UserResponse>($"/api/users/{createdId}");
        Assert.NotNull(fetchedUser);
        Assert.Equal(createdId, fetchedUser.UserId);
        Assert.Equal("Product Lead", fetchedUser.Designation);

        // 6. Update user
        var updatePayload = new UpdateUserRequest
        {
            UserName = "alice.updated",
            EmailId = "alice.updated@example.com",
            FirstName = "Alice",
            LastName = "Johnson",
            IsActive = false,
            UpdatedBy = "superadmin",
            IsBusinessApprover = true,
            IsAdmin = true,
            Designation = "VP Engineering"
        };

        var updateResponse = await _client.PutAsJsonAsync($"/api/users/{createdId}", updatePayload);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updatedUser = await updateResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(updatedUser);
        Assert.Equal("alice.updated", updatedUser.UserName);
        Assert.Equal("superadmin", updatedUser.UpdatedBy);
        Assert.NotNull(updatedUser.UpdatedOn);
        Assert.False(updatedUser.IsActive);
        Assert.True(updatedUser.IsAdmin);

        // 7. Delete user
        var deleteResponse = await _client.DeleteAsync($"/api/users/{createdId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getDeletedResponse = await _client.GetAsync($"/api/users/{createdId}");
        Assert.Equal(HttpStatusCode.NotFound, getDeletedResponse.StatusCode);
    }

    [Fact]
    public async Task CreateUser_WithoutRoleOrMandatoryFields_ReturnsValidationProblem()
    {
        await AuthorizeClientAsync(_client);

        var invalid = new CreateUserRequest
        {
            UserName = "valid_user",
            EmailId = "invalid-email",
            FirstName = "",
            CreatedBy = "admin"
        };

        var response = await _client.PostAsJsonAsync("/api/users", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAndUpdateUser_WithDuplicateUserNameOrEmail_ReturnsConflict()
    {
        await AuthorizeClientAsync(_client);

        var first = new CreateUserRequest
        {
            UserName = "unique.user",
            EmailId = "unique@example.com",
            FirstName = "First",
            CreatedBy = "admin",
            IsAdmin = true
        };
        var second = new CreateUserRequest
        {
            UserName = "second.user",
            EmailId = "second@example.com",
            FirstName = "Second",
            CreatedBy = "admin",
            IsGuestUser = true
        };

        var firstResponse = await _client.PostAsJsonAsync("/api/users", first);
        var secondResponse = await _client.PostAsJsonAsync("/api/users", second);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);

        var secondCreated = await secondResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(secondCreated);

        // Duplicate user_name on create
        var dupNameCreate = first with { EmailId = "other@example.com" };
        var dupNameResponse = await _client.PostAsJsonAsync("/api/users", dupNameCreate);
        Assert.Equal(HttpStatusCode.Conflict, dupNameResponse.StatusCode);

        // Duplicate email_id on update
        var dupEmailUpdate = new UpdateUserRequest
        {
            UserName = "second.user",
            EmailId = "UNIQUE@example.com",
            FirstName = "Second",
            UpdatedBy = "admin",
            IsGuestUser = true
        };
        var dupEmailResponse = await _client.PutAsJsonAsync($"/api/users/{secondCreated.UserId}", dupEmailUpdate);
        Assert.Equal(HttpStatusCode.Conflict, dupEmailResponse.StatusCode);
    }

    [Fact]
    public async Task UserEndpoints_WithoutToken_ReturnUnauthorized()
    {
        var unauthenticatedClient = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticatedClient.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticatedClient.GetAsync("/api/users/active")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticatedClient.GetAsync("/api/users/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticatedClient.PostAsJsonAsync("/api/users", new CreateUserRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticatedClient.PutAsJsonAsync("/api/users/1", new UpdateUserRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticatedClient.DeleteAsync("/api/users/1")).StatusCode);
    }

    [Fact]
    public async Task UserEndpoints_WithInvalidToken_ReturnUnauthorized()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt");

        var response = await _client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithValidCredentials_ReturnsBearerToken()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/token", new LoginRequest
        {
            UserName = UserApiFactory.TestUserName,
            Password = UserApiFactory.TestPassword
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotNull(token);
        Assert.False(string.IsNullOrWhiteSpace(token.AccessToken));
        Assert.Equal("Bearer", token.TokenType);
        Assert.Equal(3600, token.ExpiresIn);
    }

    [Fact]
    public async Task IssueToken_WithInvalidCredentials_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/token", new LoginRequest
        {
            UserName = UserApiFactory.TestUserName,
            Password = "wrong-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithMissingFields_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/token", new LoginRequest
        {
            UserName = "",
            Password = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

public sealed class UserApiFactory : WebApplicationFactory<Program>
{
    public const string TestUserName = "test.admin";
    public const string TestPassword = "TestAdmin@Password123!";
    private const string TestSigningKey = "integration-test-jwt-signing-key-32-bytes!";

    private readonly InMemoryUserRepository _repository = new();

    public void ResetStore() => _repository.Clear();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "UserManagementApi.Tests",
                ["Jwt:Audience"] = "UserManagementApi.Tests.Clients",
                ["Jwt:SecretKey"] = TestSigningKey,
                ["Jwt:ExpirationMinutes"] = "60",
                ["Auth:Users:0:UserName"] = TestUserName,
                ["Auth:Users:0:Password"] = TestPassword,
                ["Auth:Users:0:EmailId"] = "test.admin@example.com",
                ["Auth:Users:0:Roles:0"] = "Admin"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IUserRepository>();
            services.AddSingleton<IUserRepository>(_repository);
        });
    }
}

internal sealed class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<int, User> _users = new();
    private readonly object _sync = new();
    private int _nextId;

    public void Clear()
    {
        lock (_sync)
        {
            _users.Clear();
            _nextId = 0;
        }
    }

    public Task<User> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            EnsureUnique(request.UserName.Trim(), request.EmailId.Trim(), excludeId: null);

            var id = Interlocked.Increment(ref _nextId);
            var user = new User
            {
                UserId = id,
                UserName = request.UserName.Trim(),
                EmailId = request.EmailId.Trim(),
                FirstName = request.FirstName.Trim(),
                LastName = string.IsNullOrWhiteSpace(request.LastName) ? null : request.LastName.Trim(),
                IsActive = request.IsActive,
                CreateOn = DateTime.UtcNow,
                CreatedBy = request.CreatedBy.Trim(),
                IsBusinessOwner = request.IsBusinessOwner,
                IsBusinessApprover = request.IsBusinessApprover,
                IsAdmin = request.IsAdmin,
                IsGuestUser = request.IsGuestUser,
                Designation = string.IsNullOrWhiteSpace(request.Designation) ? null : request.Designation.Trim()
            };

            _users[id] = user;
            return Task.FromResult(user);
        }
    }

    public Task<User?> UpdateAsync(int userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (!_users.TryGetValue(userId, out var existing))
            {
                return Task.FromResult<User?>(null);
            }

            EnsureUnique(request.UserName.Trim(), request.EmailId.Trim(), excludeId: userId);

            var updated = new User
            {
                UserId = existing.UserId,
                UserName = request.UserName.Trim(),
                EmailId = request.EmailId.Trim(),
                FirstName = request.FirstName.Trim(),
                LastName = string.IsNullOrWhiteSpace(request.LastName) ? null : request.LastName.Trim(),
                IsActive = request.IsActive,
                CreateOn = existing.CreateOn,
                CreatedBy = existing.CreatedBy,
                UpdatedOn = DateTime.UtcNow,
                UpdatedBy = request.UpdatedBy.Trim(),
                IsBusinessOwner = request.IsBusinessOwner,
                IsBusinessApprover = request.IsBusinessApprover,
                IsAdmin = request.IsAdmin,
                IsGuestUser = request.IsGuestUser,
                Designation = string.IsNullOrWhiteSpace(request.Designation) ? null : request.Designation.Trim()
            };

            _users[userId] = updated;
            return Task.FromResult<User?>(updated);
        }
    }

    public Task<bool> DeleteAsync(int userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.TryRemove(userId, out _));

    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<User>>(_users.Values.OrderBy(u => u.UserId).ToList());

    public Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.TryGetValue(userId, out var user) ? user : null);

    public Task<IReadOnlyList<User>> GetActiveAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<User>>(_users.Values.Where(u => u.IsActive).OrderBy(u => u.UserId).ToList());

    private void EnsureUnique(string userName, string emailId, int? excludeId)
    {
        if (_users.Values.Any(u => u.UserId != excludeId && u.UserName.Equals(userName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DuplicateUserFieldException("user_name", $"A user with user_name '{userName}' already exists.");
        }

        if (_users.Values.Any(u => u.UserId != excludeId && u.EmailId.Equals(emailId, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DuplicateUserFieldException("email_id", $"A user with email_id '{emailId}' already exists.");
        }
    }
}
