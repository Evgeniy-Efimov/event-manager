using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Infrastructure.DbContexts;
using EventManager.Infrastructure.Models.Configuration;
using EventManager.Infrastructure.Repositories;
using EventManager.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace EventManager.UnitTests.Fixtures;

public class UserServiceFixture : BaseFixture
{
    public static readonly JwtTokenSettings JwtTokenSettings = new ()
    {
        SecretKey = "test-secret-key-for-32-char-token",
        SecurityAlgorithm = "HS256",
        Issuer = "test-issuer",
        Audience = "test-audience",
        ExpiresInMinutes = 60,
        ClockSkewInMinutes = 10
    };

    public static readonly TokenValidationParameters JwtTokenValidationParameters = new ()
    {
        ValidateIssuer = true,
        ValidIssuer = JwtTokenSettings.Issuer,

        ValidateAudience = true,
        ValidAudience = JwtTokenSettings.Audience,

        ValidateIssuerSigningKey = true,
        ValidAlgorithms = [JwtTokenSettings.SecurityAlgorithm],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtTokenSettings.SecretKey)),

        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(JwtTokenSettings.ClockSkewInMinutes)
    };

    private static IOptions<JwtTokenSettings> GetJwtTokenOptions() => Options.Create(JwtTokenSettings);

    public IJwtTokenService CreateJwtTokenService() => new JwtTokenService(DateTimeProvider, GetJwtTokenOptions());

    public static IPasswordHashService CreatePasswordHashService() => new Sha256PasswordHashService();

    public IUserService CreateUserService(
        IJwtTokenService? jwtTokenService = null,
        IPasswordHashService? passwordHashService = null,
        AppDbContext? context = null)
    {
        return new UserService(
            new UserRepository(context ?? CreateAppDbContext()),
            DateTimeProvider,
            jwtTokenService ?? CreateJwtTokenService(),
            passwordHashService ?? CreatePasswordHashService());
    }

    public override IServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();
        var context = CreateAppDbContext();
        var jwtTokenService = CreateJwtTokenService();
        var passwordHashService = CreatePasswordHashService();
        var userService = CreateUserService(jwtTokenService, passwordHashService, context);
        services.AddSingleton(_ => jwtTokenService);
        services.AddSingleton(_ => passwordHashService);
        services.AddScoped(_ => userService);
        services.AddScoped(_ => context);

        return services.BuildServiceProvider();
    }
}
