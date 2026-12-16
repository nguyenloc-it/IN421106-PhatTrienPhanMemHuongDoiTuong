namespace FreshFruitMS.Application.Authentication.Models;

public sealed record AuthTokenResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AuthenticatedUser User);

public sealed record AuthenticatedUser(Guid Id, string Username, string FullName, string Role);
