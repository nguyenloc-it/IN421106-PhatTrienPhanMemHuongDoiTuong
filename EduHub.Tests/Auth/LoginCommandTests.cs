using EduHub.Application.Abstractions;
using EduHub.Application.Auth;
using EduHub.Infrastructure.Auth;
using EduHub.Tests.Support;
using Moq;
using Xunit;

namespace EduHub.Tests.Auth;

public class LoginCommandTests
{
    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsToken()
    {
        // TODO 6.1: Arrange: mock IAccountRepository (trả TestAccounts.Member()), IPasswordHasher.Verify = true,
        //           ITokenService (ExpiresInSeconds = 3600, RefreshTokenDays = 7, GenerateAccessToken trả "jwt-token"),
        //           InMemoryRefreshTokenStore, ManualClock
        // Act: gọi LoginCommandHandler.HandleAsync
        // Assert: AccessToken và RefreshToken không rỗng
        var account = TestAccounts.Member();

        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(a => a.FindByEmailAsync(account.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify(It.IsAny<string>(), account.PasswordHash))
            .Returns(true);

        var tokens = new Mock<ITokenService>();
        tokens.SetupGet(t => t.ExpiresInSeconds).Returns(3600);
        tokens.SetupGet(t => t.RefreshTokenDays).Returns(7);
        tokens.Setup(t => t.GenerateAccessToken(account)).Returns("jwt-token");

        var store = new InMemoryRefreshTokenStore();
        var clock = new ManualClock(DateTimeOffset.UnixEpoch);
        var handler = new LoginCommandHandler(accounts.Object, hasher.Object, tokens.Object, store, clock);

        var result = await handler.HandleAsync(new LoginCommand(account.Email, "ValidPass123"));

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.Equal("jwt-token", result.AccessToken);
        Assert.Equal(3600, result.ExpiresIn);
        Assert.Single(store.Tokens);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ThrowsUnauthorized()
    {
        // TODO 6.2: IPasswordHasher.Verify trả false => Assert.ThrowsAsync<UnauthorizedAccessException>
        //           và store không được chứa refresh token nào
        var account = TestAccounts.Member();

        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(a => a.FindByEmailAsync(account.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify(It.IsAny<string>(), account.PasswordHash))
            .Returns(false);

        var tokens = new Mock<ITokenService>();
        var store = new InMemoryRefreshTokenStore();
        var clock = new ManualClock(DateTimeOffset.UnixEpoch);
        var handler = new LoginCommandHandler(accounts.Object, hasher.Object, tokens.Object, store, clock);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.HandleAsync(new LoginCommand(account.Email, "WrongPassword")));

        Assert.Empty(store.Tokens);
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        // TODO 6.3 (test MỚI, tự viết): dùng Argon2PasswordHasher thật:
        //   - Verify đúng mật khẩu => true; sai mật khẩu => false
        //   - Hash cùng một mật khẩu hai lần => hai chuỗi khác nhau (salt ngẫu nhiên)
        var hasher = new Argon2PasswordHasher();

        var hash1 = hasher.Hash("StrongPass123!");
        var hash2 = hasher.Hash("StrongPass123!");

        Assert.True(hasher.Verify("StrongPass123!", hash1));
        Assert.False(hasher.Verify("WrongPass123!", hash1));
        Assert.NotEqual(hash1, hash2);
    }
}