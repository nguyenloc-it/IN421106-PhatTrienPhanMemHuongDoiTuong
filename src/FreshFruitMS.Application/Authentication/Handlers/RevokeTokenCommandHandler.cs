using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Authentication.Commands;
using FreshFruitMS.Application.Common.Models;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Authentication.Handlers;

public sealed class RevokeTokenCommandHandler : MediatR.IRequestHandler<RevokeTokenCommand, Result<bool>>
{
    private readonly IAppDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserService _currentUserService;

    public RevokeTokenCommandHandler(
        IAppDbContext dbContext,
        IJwtTokenService jwtTokenService,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _currentUserService = currentUserService;
    }

    public async Task<Result<bool>> Handle(
        RevokeTokenCommand request,
        CancellationToken cancellationToken)
    {
        var tokenHash = _jwtTokenService.HashRefreshToken(request.RefreshToken);
        var token = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);

        if (token is not null && token.RevokedAt is null)
        {
            var familyTokens = await _dbContext.RefreshTokens
                .Where(candidate => candidate.FamilyId == token.FamilyId && candidate.RevokedAt == null)
                .ToListAsync(cancellationToken);

            var revokedAt = DateTime.UtcNow;
            foreach (var familyToken in familyTokens)
            {
                familyToken.RevokedAt = revokedAt;
                familyToken.RevokedByIp = _currentUserService.IpAddress;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
