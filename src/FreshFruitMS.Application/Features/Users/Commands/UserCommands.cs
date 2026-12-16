using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Users.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Users.Commands;

public sealed record CreateUserCommand(
    string Username,
    string Password,
    string FullName,
    string Role,
    string? Phone,
    string? Email) : IRequest<Result<UserDto>>;

public sealed record UpdateUserCommand(
    Guid Id,
    string FullName,
    string Role,
    string? Phone,
    string? Email,
    bool IsActive) : IRequest<Result<UserDto>>;

public sealed record ResetUserPasswordCommand(Guid Id, string Password)
    : IRequest<Result<UserDto>>;
