using EventManager.Domain.Enums;
using EventManager.Domain.Models;

namespace EventManager.IntegrationTests.TestData;

public static class UserDataBuilder
{
    public static User CreateUser(
        Guid? id = null,
        string? login = null,
        UserRole? role = null,
        string? passwordHash = null)
    {
        return new User(
            id: id,
            login: login ?? RandomDataBuilder.CreateRandomString(),
            role: role ?? UserRole.User,
            passwordHash: passwordHash ?? RandomDataBuilder.CreateRandomString());
    }
}
