using FreshFruitMS.Application.Common.Models;
using MediatR;

namespace FreshFruitMS.Application.Authentication.Commands;

public sealed record RevokeTokenCommand(string RefreshToken)
    : IRequest<Result<bool>>;
