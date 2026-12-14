using EventManager.Application.Models.DTO.Users;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Enums;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;
using EventManager.Infrastructure.Models.Configuration;
using EventManager.UnitTests.Fixtures;
using Microsoft.IdentityModel.Tokens;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace EventManager.UnitTests;

public class UserServiceTests(UserServiceFixture fixture) : IClassFixture<UserServiceFixture>
{
    private Mock<IDateTimeProvider> DateTimeProviderMock => fixture.DateTimeProviderMock;
    private IUserService UserService => fixture.CreateUserService();
    private static string UserPassword => BaseFixture.UserPassword;
    private static User User => BaseFixture.User;
    private static JwtTokenSettings TokenSettings => UserServiceFixture.JwtTokenSettings;
    private static TokenValidationParameters ValidationParameters => UserServiceFixture.JwtTokenValidationParameters;

    [Fact]
    public async Task CreateJwtTokenAsync_CorrectCredentials_ReturnsValidExpectedToken()
    {
        // Arrange
        var loginDto = new LoginDto(User.Login, UserPassword);

        // Act
        var token = await UserService.CreateJwtTokenAsync(loginDto);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var tokenHandler = new JwtSecurityTokenHandler();
        var principal = tokenHandler.ValidateToken(token, ValidationParameters, out var validatedToken);
        var jwtToken = Assert.IsType<JwtSecurityToken>(validatedToken);
        Assert.Equal(TokenSettings.Issuer, jwtToken.Issuer);
        Assert.Contains(TokenSettings.Audience, jwtToken.Audiences);
        Assert.Equal(User.Id.ToString(), principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal(User.Login, principal.FindFirst(ClaimTypes.Name)?.Value);
        Assert.Equal(User.Role.ToString(), principal.FindFirst(ClaimTypes.Role)?.Value);

        var expectedExpiration = DateTime.UtcNow.AddMinutes(TokenSettings.ExpiresInMinutes);
        Assert.InRange(jwtToken.ValidTo, expectedExpiration.AddMinutes(-1), expectedExpiration.AddMinutes(1));
    }

    [Fact]
    public async Task CreateJwtTokenAsync_InvalidPassword_ThrowsAuthenticationFailedException()
    {
        // Arrange
        var loginDto = new LoginDto(User.Login, Guid.NewGuid().ToString());

        // Act
        var exception = await Assert.ThrowsAsync<AuthenticationFailedException>(() => UserService.CreateJwtTokenAsync(loginDto));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal("Authentication failed", exception.Message);
    }

    [Fact]
    public async Task CreateJwtTokenAsync_NotExistedLogin_ThrowsAuthenticationFailedException()
    {
        // Arrange
        var loginDto = new LoginDto(Guid.NewGuid().ToString(), UserPassword);

        // Act
        var exception = await Assert.ThrowsAsync<AuthenticationFailedException>(() => UserService.CreateJwtTokenAsync(loginDto));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal("Authentication failed", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_NotExistedUser_ReturnsCreated()
    {
        // Arrange
        var createdAt = DateTime.UtcNow;
        DateTimeProviderMock.Setup(p => p.Now).Returns(createdAt);
        var newUserDto = new CreateUserDto()
        {
            Login = "new_user",
            Password = "NewUserPassword123!"
        };
        var expectedPasswordHash = "B0BF04A68E9185BF80C6243182B4D6CE0715A856E260D2F52E51B7A69B37AEA0";

        // Act
        var result = await UserService.CreateAsync(newUserDto);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(newUserDto.Login, result.Login);
        Assert.Equal(UserRole.User, result.Role);
        Assert.Equal(expectedPasswordHash, result.PasswordHash);
        Assert.Equal(createdAt, result.CreatedAt);
        Assert.Equal(createdAt, result.UpdatedAt);
    }

    [Fact]
    public async Task CreateAsync_AlreadyExistedUser_ThrowsUserAlreadyExistsException()
    {
        // Arrange
        var newUserDto = new CreateUserDto()
        {
            Login = User.Login,
            Password = "NewUserPassword123!"
        };

        // Act
        var exception = await Assert.ThrowsAsync<UserAlreadyExistsException>(() => UserService.CreateAsync(newUserDto));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal("User already exists", exception.Message);
    }
}
