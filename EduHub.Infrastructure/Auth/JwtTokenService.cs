using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EduHub.Application.Abstractions;
using EduHub.Application.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace EduHub.Infrastructure.Auth;

public class JwtTokenService(IConfiguration config, TimeProvider clock) : ITokenService
{
    public int ExpiresInSeconds => (int.TryParse(config["JwtSettings:ExpiryMinutes"], out var m) ? m : 60) * 60;
    public int RefreshTokenDays => int.TryParse(config["JwtSettings:RefreshTokenDays"], out var d) ? d : 7;

    public string GenerateAccessToken(Account account)
    {
        // TODO 2.1: đọc JwtSettings:Secret; ném lỗi nếu null hoặc ngắn hơn 32 byte
        var secret = config["JwtSettings:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
            throw new InvalidOperationException("JwtSettings:Secret phải được cấu hình và dài tối thiểu 32 byte.");

        // TODO 2.2: tạo claims: sub (account.Id), email, jti (Guid mới)
        //           + mỗi role trong account.Roles thành claim "role"
        //           + mọi claim riêng trong account.Claims (vd: permission = qr.issue)
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, account.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in account.Roles)
        {
            claims.Add(new Claim("role", role));
        }

        foreach (var claim in account.Claims)
        {
            claims.Add(new Claim(claim.Type, claim.Value));
        }

        // TODO 2.3: tạo JwtSecurityToken (issuer, audience, expires = now + ExpiresInSeconds),
        //           ký HMAC-SHA256 bằng SymmetricSecurityKey, rồi WriteToken
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = clock.GetUtcNow().UtcDateTime;

        var token = new JwtSecurityToken(
            issuer: config["JwtSettings:Issuer"],
            audience: config["JwtSettings:Audience"],
            claims: claims,
            notBefore: now,
            expires: now.AddSeconds(ExpiresInSeconds),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}