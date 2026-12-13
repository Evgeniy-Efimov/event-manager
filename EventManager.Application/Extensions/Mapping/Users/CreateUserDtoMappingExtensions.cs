using EventManager.Application.Models.DTO.Users;
using EventManager.Domain.Enums;
using EventManager.Domain.Models;

namespace EventManager.Application.Extensions.Mapping.Users;

public static class CreateUserDtoMappingExtensions
{
    public static User ToDomain(this CreateUserDto userDto, string passwordHash, DateTime createdAt)
    {
        return new User(
            userDto.Login,
            userDto.Role ?? UserRole.User,
            passwordHash,
            createdAt: createdAt);
    }
}
