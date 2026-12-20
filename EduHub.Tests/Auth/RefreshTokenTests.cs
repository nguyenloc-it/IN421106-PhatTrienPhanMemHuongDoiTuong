using EduHub.Application.Abstractions;
using EduHub.Application.Auth;
using EduHub.Tests.Support;
using Moq;
using Xunit;

namespace EduHub.Tests.Auth;

public class RefreshTokenTests
{
    private static (LoginCommandHandler Login, RefreshCommandHandler Refresh, InMemoryRefreshTokenStore Store, ManualClock Clock, Account Account)
        CreateSut()
    {
        var account = TestAccounts.Member();

        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(a => a.FindByEmailAsync(account.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);
        accounts.Setup(a => a.FindByIdAsync(account.Id, It.IsAny<CancellationToken>()))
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

        var login = new LoginCommandHandler(accounts.Object, hasher.Object, tokens.Object, store, clock);
        var refresh = new RefreshCommandHandler(accounts.Object, tokens.Object, store, clock);

        return (login, refresh, store, clock, account);
    }

    [Fact]
    public async Task Refresh_WithValidToken_ReturnsNewPairAndRevokesOld()
    {
        // TODO 6.4: đăng nhập lấy refresh token A; gọi RefreshCommandHandler với A
        //           => nhận refresh token B khác A, và token A trong store đã IsRevoked
        var (login, refresh, store, _, account) = CreateSut();
        var first = await login.HandleAsync(new LoginCommand(account.Email, "ValidPass123"));

        var second = await refresh.HandleAsync(new RefreshCommand(first.RefreshToken));

        Assert.False(string.IsNullOrWhiteSpace(second.RefreshToken));
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        var oldStored = await store.FindByHashAsync(RefreshTokens.Hash(first.RefreshToken));
        Assert.NotNull(oldStored);
        Assert.True(oldStored!.IsRevoked);
    }

    [Fact]
    public async Task Refresh_ReusingOldToken_RevokesWholeSession()
    {
        // TODO 6.5: sau khi đổi A lấy B, dùng lại A => UnauthorizedAccessException,
        //           và B cũng bị từ chối (cả phiên bị thu hồi)
        var (login, refresh, _, _, account) = CreateSut();
        var first = await login.HandleAsync(new LoginCommand(account.Email, "ValidPass123"));
        var second = await refresh.HandleAsync(new RefreshCommand(first.RefreshToken));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            refresh.HandleAsync(new RefreshCommand(first.RefreshToken)));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            refresh.HandleAsync(new RefreshCommand(second.RefreshToken)));
    }

    [Fact]
    public async Task Refresh_AfterExpiry_IsRejected()
    {
        // TODO 6.6: ManualClock.Advance(TimeSpan.FromDays(8)) rồi refresh => UnauthorizedAccessException
        var (login, refresh, _, clock, account) = CreateSut();
        var first = await login.HandleAsync(new LoginCommand(account.Email, "ValidPass123"));

        clock.Advance(TimeSpan.FromDays(8));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            refresh.HandleAsync(new RefreshCommand(first.RefreshToken)));
    }
}