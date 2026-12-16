using FreshFruitMS.Application.Authentication.Models;
using FreshFruitMS.Application.Common.Models;
using MediatR;

namespace FreshFruitMS.Application.Authentication.Queries;

public sealed record GetCurrentUserQuery : IRequest<Result<CurrentUserResponse>>;
