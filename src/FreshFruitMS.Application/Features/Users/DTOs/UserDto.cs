namespace FreshFruitMS.Application.Features.Users.DTOs;

public sealed record UserDto(
    Guid Id,
    string Username,
    string FullName,
    string Role,
    string? Phone,
    string? Email,
    bool IsActive,
    DateTime? LastLoginAt,
    DateTime CreatedAt);
