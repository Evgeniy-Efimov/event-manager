using EventManager.Domain.Enums;
using System.Security.Authentication;
using System.Security.Claims;

namespace EventManager.Application.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetId(this ClaimsPrincipal claimsPrincipal)
    {
        var userId = claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
            throw new AuthenticationException();

        return Guid.Parse(userId);
    }

    public static UserRole GetRole(this ClaimsPrincipal claimsPrincipal)
    {
        var role = claimsPrincipal.FindFirst(ClaimTypes.Role)?.Value;

        if (string.IsNullOrEmpty(role))
            throw new AuthenticationException();

        return Enum.Parse<UserRole>(role);
    }
}
