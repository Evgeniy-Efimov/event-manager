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
    public async Task<string> CreateJwtTokenAsync(LoginDto loginDto, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetAsync(loginDto.Login, allowNotFound: true, cancellationToken: cancellationToken);

        if (user is null || !passwordHashService.VerifyPassword(loginDto.Password, user.PasswordHash))
            throw new AuthenticationFailedException();

        return jwtTokenService.GenerateToken(user);
    }

    public async Task<User> CreateAsync(CreateUserDto userDto, CancellationToken cancellationToken = default)
    {
        var existedUser = await userRepository.GetAsync(userDto.Login, allowNotFound: true, cancellationToken: cancellationToken);

        if (existedUser is not null)
            throw new UserAlreadyExistsException();

        var user = userDto.ToDomain(passwordHashService.GetPasswordHash(userDto.Password), dateTimeProvider.Now);
        await userRepository.AddAsync(user, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        return user;
    }
}
