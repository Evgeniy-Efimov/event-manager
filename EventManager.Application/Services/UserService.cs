using EventManager.Application.Extensions.Mapping.Users;
using EventManager.Application.Models.DTO.Users;
using EventManager.Application.Repositories;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;

namespace EventManager.Application.Services;

public class UserService(
    IUserRepository userRepository,
    IDateTimeProvider dateTimeProvider,
    IJwtTokenService jwtTokenService,
    IPasswordHashService passwordHashService) : IUserService
{
    public Task<User> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return userRepository.GetAsync(id, cancellationToken: cancellationToken);
    }

    public Task<User> GetAsync(string login, CancellationToken cancellationToken = default)
    {
        return userRepository.GetAsync(login, cancellationToken: cancellationToken);
    }

    public async Task<string> CreateJwtTokenAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        var user = await GetAsync(login, cancellationToken: cancellationToken);

        if (!passwordHashService.VerifyPassword(password, user.PasswordHash))
            throw new AuthenticationFailedException();

        return jwtTokenService.GenerateToken(user);
    }

    public async Task<User> CreateAsync(CreateUserDto userDto, CancellationToken cancellationToken = default)
    {
        var user = userDto.ToDomain(passwordHashService.GetPasswordHash(userDto.Password), dateTimeProvider.Now);
        await userRepository.AddAsync(user, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        return user;
    }
}
