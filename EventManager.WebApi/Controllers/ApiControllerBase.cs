using EventManager.Domain.Models.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EventManager.WebApi.Controllers;

[Authorize]
[ApiController]
public abstract class ApiControllerBase(IHttpContextAccessor httpContextAccessor) : ControllerBase
{
    protected ClaimsPrincipal GetUser()
    {
        return httpContextAccessor?.HttpContext?.User ?? throw new AuthenticationFailedException();
    }
}
