using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Channels;

namespace EventManager.Application.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        return services
            .AddSingleton<IDateTimeProvider, UtcDateTimeProvider>()

            .AddInMemoryQueue<Booking>()
            .AddSingleton<ILockProvider<Event>, SemaphoreLockProvider<Event>>()

            .AddScoped<IEventService, EventService>()
            .AddScoped<IBookingService, BookingService>();
    }

    private static IServiceCollection AddInMemoryQueue<TEntity>(this IServiceCollection services) where TEntity : BaseEntity
    {
        return services
            .AddSingleton(Channel.CreateUnbounded<TEntity>())
            .AddSingleton<IQueue<TEntity>, InMemoryQueue<TEntity>>();
    }
}
