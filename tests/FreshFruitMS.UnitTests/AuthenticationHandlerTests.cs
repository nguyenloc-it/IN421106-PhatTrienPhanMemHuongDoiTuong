using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Authentication.Handlers;
using FreshFruitMS.Application.Authentication.Models;
using FreshFruitMS.Application.Authentication.Validators;
using FreshFruitMS.Application.Authentication.Commands;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FreshFruitMS.UnitTests;

public sealed class AuthenticationHandlerTests
{
    [Fact]
    public async Task Login_creates_access_and_refresh_tokens_for_active_user()
    {
        await using var db = CreateContext();
        var user = new User
        {
            Username = "admin",
            PasswordHash = "hashed:correct-password",
            FullName = "Test Administrator",
            Role = UserRole.Admin,
            IsActive = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var handler = new LoginCommandHandler(
            db,
            new TestPasswordHasher(),
            new TestJwtTokenService(),
            new TestCurrentUserService(),
            NullLogger<LoginCommandHandler>.Instance);

        var result = await handler.Handle(
            new LoginCommand(" admin ", "correct-password"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("access-token", result.Value!.AccessToken);
        Assert.Equal("refresh-token", result.Value.RefreshToken);
        Assert.Equal("Admin", result.Value.User.Role);
        Assert.Single(await db.RefreshTokens.ToListAsync());
        Assert.NotNull(user.LastLoginAt);
    }

    [Fact]
    public void Login_validator_rejects_missing_credentials()
    {
        var validator = new LoginCommandValidator();
        var result = validator.Validate(new LoginCommand("", ""));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(LoginCommand.Username));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(LoginCommand.Password));
    }

    private static TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestAppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new TestAppDbContext(options);
    }

    private sealed class TestPasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hashed:{password}";

        public bool Verify(string password, string passwordHash) =>
            passwordHash == Hash(password);
    }

    private sealed class TestJwtTokenService : IJwtTokenService
    {
        public AccessToken CreateAccessToken(User user) =>
            new("access-token", DateTime.UtcNow.AddMinutes(15));

        public RefreshTokenValue CreateRefreshToken() =>
            new("refresh-token", "refresh-token-hash", DateTime.UtcNow.AddDays(7));

        public string HashRefreshToken(string refreshToken) => $"hash:{refreshToken}";
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => null;
        public string? Username => null;
        public string? Role => null;
        public string? IpAddress => "127.0.0.1";
        public bool IsAuthenticated => false;
    }
}
