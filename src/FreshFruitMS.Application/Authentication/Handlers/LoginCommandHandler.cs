using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Authentication.Commands;
using FreshFruitMS.Application.Authentication.Models;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FreshFruitMS.Application.Authentication.Handlers;

public sealed class LoginCommandHandler : MediatR.IRequestHandler<LoginCommand, Result<AuthTokenResponse>>
{
    private const string InvalidCredentialsMessage = "The username or password is incorrect.";
    private readonly IAppDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<LoginCommandHandler> _logger;

    public LoginCommandHandler(
        IAppDbContext dbContext,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        ICurrentUserService currentUserService,
        ILogger<LoginCommandHandler> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<Result<AuthTokenResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var normalizedUsername = username.ToLower();
        var user = await _dbContext.Users
            .SingleOrDefaultAsync(candidate => candidate.Username.ToLower() == normalizedUsername, cancellationToken);

        if (user is null || !user.IsActive || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            _dbContext.AuditLogs.Add(new AuditLog
            {
                Action = "AuthenticationFailed",
                EntityName = "User",
                EntityId = user?.Id.ToString(),
                IpAddress = _currentUserService.IpAddress
            });
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogWarning(
                "Authentication failed for username {Username} from {IpAddress}",
                username,
                _currentUserService.IpAddress);

            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        var accessToken = _jwtTokenService.CreateAccessToken(user);
        var refreshToken = _jwtTokenService.CreateRefreshToken();
        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            FamilyId = Guid.NewGuid(),
            TokenHash = refreshToken.Hash,
            ExpiresAt = refreshToken.ExpiresAtUtc,
            CreatedByIp = _currentUserService.IpAddress
        });
        user.LastLoginAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<AuthTokenResponse>.Success(
            new AuthTokenResponse(
                accessToken.Value,
                accessToken.ExpiresAtUtc,
                refreshToken.Value,
                refreshToken.ExpiresAtUtc,
                new AuthenticatedUser(user.Id, user.Username, user.FullName, JwtTokenRoles.GetRoleName(user.Role))));
    }
}
