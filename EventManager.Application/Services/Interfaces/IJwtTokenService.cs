using EventManager.Domain.Models;

namespace EventManager.Application.Services.Interfaces;

public interface IJwtTokenService
{
    string GenerateToken(User user);
}
