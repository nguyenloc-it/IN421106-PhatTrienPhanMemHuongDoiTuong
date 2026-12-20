using EduHub.Application.Abstractions;

namespace EduHub.Application.Auth;

public record RefreshCommand(string RefreshToken);

/// <summary>Đổi refresh token lấy cặp token mới (xoay vòng) hoặc đăng xuất (thu hồi).</summary>
public class RefreshCommandHandler(
    IAccountRepository accounts,
    ITokenService tokens,
    IRefreshTokenStore store,
    TimeProvider clock)
{
    public async Task<LoginResult> HandleAsync(RefreshCommand command, CancellationToken ct = default)
    {
        // TODO 2.7: băm token nhận được (RefreshTokens.Hash) rồi tìm trong store; không thấy => UnauthorizedAccessException
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            throw new UnauthorizedAccessException("Refresh token không hợp lệ.");

        var tokenHash = RefreshTokens.Hash(command.RefreshToken);
        var stored = await store.FindByHashAsync(tokenHash, ct);
        if (stored is null)
            throw new UnauthorizedAccessException("Refresh token không hợp lệ.");

        var now = clock.GetUtcNow().UtcDateTime;

        // TODO 2.8: token ĐÃ BỊ THU HỒI mà vẫn được dùng lại => nghi bị đánh cắp:
        //           store.RevokeAllAsync(userId, now) + SaveChangesAsync, rồi ném UnauthorizedAccessException
        if (stored.IsRevoked)
        {
            await store.RevokeAllAsync(stored.UserId, now, ct);
            await store.SaveChangesAsync(ct);
            throw new UnauthorizedAccessException("Refresh token đã bị thu hồi. Vui lòng đăng nhập lại.");
        }

        // TODO 2.9: token hết hạn => UnauthorizedAccessException
        if (stored.ExpiresAt <= now)
            throw new UnauthorizedAccessException("Refresh token đã hết hạn.");

        // TODO 2.10: tìm account theo stored.UserId; thu hồi token cũ (stored.Revoke(now));
        //            phát cặp mới bằng LoginCommandHandler.IssueAsync(...)
        var account = await accounts.FindByIdAsync(stored.UserId, ct);
        if (account is null)
            throw new UnauthorizedAccessException("Tài khoản không tồn tại.");

        stored.Revoke(now);
        return await LoginCommandHandler.IssueAsync(account, tokens, store, clock, ct);
    }

    public async Task LogoutAsync(RefreshCommand command, CancellationToken ct = default)
    {
        // TODO 2.11: tìm token theo bản băm; có thì Revoke + SaveChanges; không có cũng KHÔNG báo lỗi
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            return;

        var tokenHash = RefreshTokens.Hash(command.RefreshToken);
        var stored = await store.FindByHashAsync(tokenHash, ct);
        if (stored is null)
            return;

        stored.Revoke(clock.GetUtcNow().UtcDateTime);
        await store.SaveChangesAsync(ct);
    }
}