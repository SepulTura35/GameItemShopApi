using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GameItemShopApi.Models;
using Microsoft.IdentityModel.Tokens;

namespace GameItemShopApi.Services;

public class TokenService(IConfiguration config)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(2);

    // sessionId token'ın içine "jti" olarak yazılır, Redis'teki oturumla eşleştirilir.
    public (string Token, DateTime ExpiresAt) Create(User user, string sessionId)
    {
        var expiresAt = DateTime.UtcNow.Add(Lifetime);

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role),
            new(JwtRegisteredClaimNames.Jti, sessionId)
        ];

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
