using FreshFruitMS.Application.Authentication.Models;
using FreshFruitMS.Domain.Entities;

namespace FreshFruitMS.Application.Abstractions;

public interface IJwtTokenService
{
    AccessToken CreateAccessToken(User user);
    RefreshTokenValue CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
