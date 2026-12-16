using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Authentication.Commands;
using FreshFruitMS.Application.Authentication.Models;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Authentication.Handlers;

public sealed class RefreshTokenCommandHandler : MediatR.IRequestHandler<RefreshTokenCommand, Result<AuthTokenResponse>>
{
    private readonly IAppDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserService _currentUserService;

    public RefreshTokenCommandHandler(
        IAppDbContext dbContext,
        IJwtTokenService jwtTokenService,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _currentUserService = currentUserService;
    }

    public async Task<Result<AuthTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        var tokenHash = _jwtTokenService.HashRefreshToken(request.RefreshToken);
        var storedToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            throw new UnauthorizedException("The refresh token is invalid.");
        }

        if (storedToken.RevokedAt is not null)
        {
            await RevokeFamilyAsync(storedToken.FamilyId, cancellationToken);
            throw new UnauthorizedException("The refresh token has already been used or revoked.");
        }

        if (storedToken.ExpiresAt <= DateTime.UtcNow)
        {
            storedToken.RevokedAt = DateTime.UtcNow;
            storedToken.RevokedByIp = _currentUserService.IpAddress;
            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new UnauthorizedException("The refresh token has already been used or revoked.");
            }
            throw new UnauthorizedException("The refresh token has expired.");
        }

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(candidate => candidate.Id == storedToken.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            await RevokeFamilyAsync(storedToken.FamilyId, cancellationToken);
            throw new UnauthorizedException("The user account is unavailable.");
        }

        var accessToken = _jwtTokenService.CreateAccessToken(user);
        var replacement = _jwtTokenService.CreateRefreshToken();
        storedToken.RevokedAt = DateTime.UtcNow;
        storedToken.RevokedByIp = _currentUserService.IpAddress;
        storedToken.ReplacedByTokenHash = replacement.Hash;
        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            FamilyId = storedToken.FamilyId,
            TokenHash = replacement.Hash,
            ExpiresAt = replacement.ExpiresAtUtc,
            CreatedByIp = _currentUserService.IpAddress
        });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new UnauthorizedException("The refresh token has already been used or revoked.");
        }

        return Result<AuthTokenResponse>.Success(
            new AuthTokenResponse(
                accessToken.Value,
                accessToken.ExpiresAtUtc,
                replacement.Value,
                replacement.ExpiresAtUtc,
                new AuthenticatedUser(user.Id, user.Username, user.FullName, JwtTokenRoles.GetRoleName(user.Role))));
    }

    private async Task RevokeFamilyAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var activeTokens = await _dbContext.RefreshTokens
            .Where(token => token.FamilyId == familyId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);

        var revokedAt = DateTime.UtcNow;
        foreach (var token in activeTokens)
        {
            token.RevokedAt = revokedAt;
            token.RevokedByIp = _currentUserService.IpAddress;
        }

        if (activeTokens.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
