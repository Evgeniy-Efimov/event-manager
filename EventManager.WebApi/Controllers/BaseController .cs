using EventManager.Domain.Models.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EventManager.WebApi.Controllers;

[ApiController]
public abstract class BaseController(IHttpContextAccessor httpContextAccessor) : ControllerBase
{
    protected ClaimsPrincipal GetUser()
    {
        return httpContextAccessor?.HttpContext?.User ?? throw new AuthenticationFailedException();
    }
}
