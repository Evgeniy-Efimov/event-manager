using EventManager.Domain.Enums;
using EventManager.Domain.Models.Exceptions;
using System.Security.Claims;

namespace EventManager.Application.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetId(this ClaimsPrincipal claimsPrincipal)
    {
        var userId = claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
            throw new AuthenticationFailedException();

        return Guid.Parse(userId);
    }

    public static UserRole GetRole(this ClaimsPrincipal claimsPrincipal)
    {
        var role = claimsPrincipal.FindFirst(ClaimTypes.Role)?.Value;

        if (string.IsNullOrEmpty(role))
            throw new AuthenticationFailedException();

        return Enum.Parse<UserRole>(role);
    }
}
