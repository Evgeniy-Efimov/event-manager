using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Models;
using Microsoft.Extensions.DependencyInjection;

namespace EventManager.Application.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        return services
            .AddSingleton<IDateTimeProvider, UtcDateTimeProvider>()
            .AddSingleton<ILockProvider<Event>, SemaphoreLockProvider<Event>>()

            .AddScoped<IEventService, EventService>()
            .AddScoped<IBookingService, BookingService>()
            .AddScoped<IUserService, UserService>();
    }
}
