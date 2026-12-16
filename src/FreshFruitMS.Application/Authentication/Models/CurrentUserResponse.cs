namespace FreshFruitMS.Application.Authentication.Models;

public sealed record CurrentUserResponse(
    Guid Id,
    string Username,
    string FullName,
    string Role,
    string? Email,
    string? Phone);
