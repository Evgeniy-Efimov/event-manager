using EventManager.Application.Models.DTO.Users;
using EventManager.Domain.Models;

namespace EventManager.Application.Services.Interfaces;

public interface IUserService
{
    Task<User> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User> GetAsync(string login, CancellationToken cancellationToken = default);
    Task<string> CreateJwtTokenAsync(string login, string password, CancellationToken cancellationToken = default);
    Task<User> CreateAsync(CreateUserDto userDto, CancellationToken cancellationToken = default);
}
