using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Authentication.Models;
using FreshFruitMS.Application.Authentication.Queries;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Authentication.Handlers;

public sealed class GetCurrentUserQueryHandler
    : MediatR.IRequestHandler<GetCurrentUserQuery, Result<CurrentUserResponse>>
{
    private readonly IAppDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public GetCurrentUserQueryHandler(IAppDbContext dbContext, ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<Result<CurrentUserResponse>> Handle(
        GetCurrentUserQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("Authentication is required.");
        var user = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId && candidate.IsActive, cancellationToken)
            ?? throw new EntityNotFoundException("User", userId);

        return Result<CurrentUserResponse>.Success(
            new CurrentUserResponse(
                user.Id,
                user.Username,
                user.FullName,
                JwtTokenRoles.GetRoleName(user.Role),
                user.Email,
                user.Phone));
    }
}
