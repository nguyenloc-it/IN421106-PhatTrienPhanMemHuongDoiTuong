using FreshFruitMS.Application.Authentication.Models;
using FreshFruitMS.Application.Common.Models;
using MediatR;

namespace FreshFruitMS.Application.Authentication.Commands;

public sealed record LoginCommand(string Username, string Password)
    : IRequest<Result<AuthTokenResponse>>;
