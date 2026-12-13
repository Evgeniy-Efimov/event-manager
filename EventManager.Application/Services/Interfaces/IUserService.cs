using EventManager.Application.Models.DTO.Users;
using EventManager.Domain.Models;

namespace EventManager.Application.Services.Interfaces;

public interface IUserService
{
    Task<string> CreateJwtTokenAsync(LoginDto loginDto, CancellationToken cancellationToken = default);
    Task<User> CreateAsync(CreateUserDto userDto, CancellationToken cancellationToken = default);
}
