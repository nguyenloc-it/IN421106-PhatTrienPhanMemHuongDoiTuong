namespace FreshFruitMS.Application.Authentication.Models;

public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);
