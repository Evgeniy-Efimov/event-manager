using EventManager.Application.Repositories;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Models;
using EventManager.Infrastructure.BackgroundServices;
using EventManager.Infrastructure.DbContexts;
using EventManager.Infrastructure.Models.Configuration;
using EventManager.Infrastructure.Queues;
using EventManager.Infrastructure.Repositories;
using EventManager.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EventManager.Infrastructure.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        return services
            .AddDbContext<AppDbContext>(options => options
                .ConfigureDatabase(configuration.GetConnectionString("Default")
                    ?? throw new InvalidOperationException("Connection string 'Default' not found")))

            .AddScoped<IEventRepository, EventRepository>()
            .AddScoped<IBookingRepository, BookingRepository>()
            .AddScoped<IUserRepository, UserRepository>()
            .AddInMemoryQueue<Booking>()

            .Configure<JwtTokenSettings>(configuration.GetSection(JwtTokenSettings.SectionName))
            .AddSingleton<IPasswordHashService, Sha256PasswordHashService>()
            .AddSingleton<IJwtTokenService, JwtTokenService>()

            .AddHostedService<BookingBackgroundService>();
    }

    public static DbContextOptionsBuilder ConfigureDatabase(this DbContextOptionsBuilder options, string connectionString)
    {
        return options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();
    }

    private static IServiceCollection AddInMemoryQueue<TEntity>(this IServiceCollection services) where TEntity : BaseEntity
    {
        return services
            .AddSingleton<IQueue<TEntity>, InMemoryQueue<TEntity>>();
    }
}
