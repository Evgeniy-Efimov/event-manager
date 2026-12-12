using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Models;
using EventManager.Infrastructure.Models.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace EventManager.Infrastructure.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly JwtTokenSettings _jwtTokenSettings;

    public JwtTokenService(IDateTimeProvider dateTimeProvider,
        IOptions<JwtTokenSettings> jwtTokenSettings)
    {
        _dateTimeProvider = dateTimeProvider;
        _jwtTokenSettings = jwtTokenSettings.Value;
    }

    public string GenerateToken(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Login),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtTokenSettings.SecretKey));
        var credentials = new SigningCredentials(key, _jwtTokenSettings.SecurityAlgorithm);

        var token = new JwtSecurityToken(
            issuer: _jwtTokenSettings.Issuer,
            audience: _jwtTokenSettings.Audience,
            claims: claims,
            expires: _dateTimeProvider.Now.AddMinutes(_jwtTokenSettings.ExpiresInMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
