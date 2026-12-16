namespace FreshFruitMS.Application.Authentication.Models;

public sealed record RefreshTokenValue(string Value, string Hash, DateTime ExpiresAtUtc);
