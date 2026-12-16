using System.Text.Json;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Authentication;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Users.Commands;
using FreshFruitMS.Application.Features.Users.DTOs;
using FreshFruitMS.Application.Features.Users.Queries;
using FreshFruitMS.Application.Features.Users;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Users.Handlers;

public sealed class CreateUserHandler(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateUserCommand, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken)
    {
        var user = new User
        {
            Username = request.Username.Trim(),
            PasswordHash = passwordHasher.Hash(request.Password),
            FullName = request.FullName.Trim(),
            Role = UserRoleMapper.Parse(request.Role),
            Phone = Clean(request.Phone),
            Email = Clean(request.Email),
            IsActive = true
        };
        db.Users.Add(user);
        db.AuditLogs.Add(new AuditLog
        {
            UserId = currentUser.UserId,
            Action = "UserCreated",
            EntityName = nameof(User),
            EntityId = user.Id.ToString(),
            NewValues = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                user.Username,
                user.FullName,
                Role = JwtTokenRoles.GetRoleName(user.Role),
                user.IsActive
            })),
            IpAddress = currentUser.IpAddress
        });
        await db.SaveChangesAsync(cancellationToken);
        return Result<UserDto>.Success(user.ToDto());
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class UpdateUserHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<UpdateUserCommand, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(
        UpdateUserCommand request,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("User", request.Id);
        var role = UserRoleMapper.Parse(request.Role);

        if (currentUser.UserId == user.Id && !request.IsActive)
        {
            throw new BusinessRuleException("You cannot deactivate your own account.");
        }

        if (user.IsActive && user.Role == UserRole.Admin &&
            (!request.IsActive || role != UserRole.Admin))
        {
            var activeAdmins = await db.Users.CountAsync(
                item => item.IsActive && item.Role == UserRole.Admin,
                cancellationToken);
            if (activeAdmins <= 1)
            {
                throw new BusinessRuleException("At least one active Admin account must remain.");
            }
        }

        var oldValues = new
        {
            user.FullName,
            Role = JwtTokenRoles.GetRoleName(user.Role),
            user.IsActive
        };
        user.FullName = request.FullName.Trim();
        user.Role = role;
        user.Phone = Clean(request.Phone);
        user.Email = Clean(request.Email);
        user.IsActive = request.IsActive;
        if (!user.IsActive)
        {
            await UserTokenRevocation.RevokeActiveRefreshTokensAsync(
                db, user.Id, currentUser.IpAddress, cancellationToken);
        }

        db.AuditLogs.Add(new AuditLog
        {
            UserId = currentUser.UserId,
            Action = "UserUpdated",
            EntityName = nameof(User),
            EntityId = user.Id.ToString(),
            OldValues = JsonDocument.Parse(JsonSerializer.Serialize(oldValues)),
            NewValues = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                user.FullName,
                Role = JwtTokenRoles.GetRoleName(user.Role),
                user.IsActive
            })),
            IpAddress = currentUser.IpAddress
        });
        await db.SaveChangesAsync(cancellationToken);
        return Result<UserDto>.Success(user.ToDto());
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class ResetUserPasswordHandler(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    ICurrentUserService currentUser)
    : IRequestHandler<ResetUserPasswordCommand, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(
        ResetUserPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("User", request.Id);
        user.PasswordHash = passwordHasher.Hash(request.Password);
        await UserTokenRevocation.RevokeActiveRefreshTokensAsync(
            db, user.Id, currentUser.IpAddress, cancellationToken);
        db.AuditLogs.Add(new AuditLog
        {
            UserId = currentUser.UserId,
            Action = "UserPasswordReset",
            EntityName = nameof(User),
            EntityId = user.Id.ToString(),
            IpAddress = currentUser.IpAddress
        });
        await db.SaveChangesAsync(cancellationToken);
        return Result<UserDto>.Success(user.ToDto());
    }
}

public sealed class GetUsersHandler(IAppDbContext db)
    : IRequestHandler<GetUsersQuery, PagedResult<UserDto>>
{
    public async Task<PagedResult<UserDto>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(user =>
                user.Username.ToLower().Contains(search) ||
                user.FullName.ToLower().Contains(search));
        }

        if (UserRoleMapper.IsSupported(request.Role))
        {
            var role = UserRoleMapper.Parse(request.Role!);
            query = query.Where(user => user.Role == role);
        }

        if (request.IsActive is not null)
        {
            query = query.Where(user => user.IsActive == request.IsActive);
        }

        query = (request.SortBy, request.SortDirection) switch
        {
            ("fullName", "desc") => query.OrderByDescending(user => user.FullName),
            ("fullName", _) => query.OrderBy(user => user.FullName),
            ("createdAt", "desc") => query.OrderByDescending(user => user.CreatedAt),
            ("createdAt", _) => query.OrderBy(user => user.CreatedAt),
            ("username", "desc") => query.OrderByDescending(user => user.Username),
            _ => query.OrderBy(user => user.Username)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(user => new UserDto(
                user.Id,
                user.Username,
                user.FullName,
                user.Role == UserRole.WarehouseStaff ? "Warehouse" : user.Role.ToString(),
                user.Phone,
                user.Email,
                user.IsActive,
                user.LastLoginAt,
                user.CreatedAt))
            .ToListAsync(cancellationToken);
        return new PagedResult<UserDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}

internal static class UserMappings
{
    public static UserDto ToDto(this User user) =>
        new(user.Id, user.Username, user.FullName, JwtTokenRoles.GetRoleName(user.Role),
            user.Phone, user.Email, user.IsActive, user.LastLoginAt, user.CreatedAt);
}

internal static class UserTokenRevocation
{
    public static async Task RevokeActiveRefreshTokensAsync(
        IAppDbContext db,
        Guid userId,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var tokens = await db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);
        var revokedAt = DateTime.UtcNow;
        foreach (var token in tokens)
        {
            token.RevokedAt = revokedAt;
            token.RevokedByIp = ipAddress;
        }
    }
}

