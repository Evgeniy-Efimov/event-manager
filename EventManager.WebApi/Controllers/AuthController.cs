using EventManager.Application.Models.DTO.Users;
using EventManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManager.WebApi.Controllers;

[Route("api/[controller]")]
public class AuthController(
    IUserService userService,
    IHttpContextAccessor httpContextAccessor) : ApiControllerBase(httpContextAccessor)
{
    /// <summary>
    /// Create user
    /// </summary>
    /// <param name="userDto">CreateUserDto</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Empty response with status 204</returns>
    [AllowAnonymous]
    [HttpPost("register")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUserDto userDto, CancellationToken cancellationToken)
    {
        _ = await userService.CreateAsync(userDto, cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Create JWT token
    /// </summary>
    /// <param name="loginDto">LoginDto</param>
    /// <param name="cancellationToken"></param>
    /// <returns>JWT token</returns>
    [AllowAnonymous]
    [HttpPost("login")]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto, CancellationToken cancellationToken)
    {
        var token = await userService.CreateJwtTokenAsync(loginDto, cancellationToken);

        return Ok(token);
    }
}
