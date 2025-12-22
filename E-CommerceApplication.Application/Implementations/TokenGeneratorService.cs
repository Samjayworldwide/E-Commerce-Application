using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Infrastructure.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace E_CommerceApplication.Application.Implementations;

public class TokenGeneratorService(IOptions<JwtSettings> jwtOptions) : ITokenGeneratorService
{
    private readonly JwtSettings _jwtSettings = jwtOptions.Value ?? throw new ArgumentNullException(nameof(jwtOptions));

    public string GenerateJwtToken(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));

        var signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);

        var tokenDescriptor = new JwtSecurityToken(issuer: _jwtSettings.Issuer, audience: _jwtSettings.Audience,
            claims: claims, expires: DateTime.UtcNow.AddMinutes(30), signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }

    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];

        using var randomNumberGenerator = RandomNumberGenerator.Create();
        
        randomNumberGenerator.GetBytes(randomNumber);
        
        return Convert.ToBase64String(randomNumber);
    }
}