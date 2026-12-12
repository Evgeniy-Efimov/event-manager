using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Models;
using EventManager.Infrastructure.DbContexts;
using EventManager.Infrastructure.Queues;
using EventManager.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace EventManager.UnitTests.Fixtures;

public class BookingServiceFixture : EventServiceFixture
{
    public IBookingService CreateBookingService(
        IEventService? eventService = null,
        IQueue<Booking>? bookingQueue = null,
        AppDbContext? context = null)
    {
        return new BookingService(
            new BookingRepository(context ?? CreateAppDbContext()),
            new UserRepository(context ?? CreateAppDbContext()),
            bookingQueue ?? new InMemoryQueue<Booking>(),
            new SemaphoreLockProvider<Event>(),
            eventService ?? CreateEventService(),
            DateTimeProvider);
    }

    public override IServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();
        var bookingQueue = new InMemoryQueue<Booking>();
        var context = CreateAppDbContext();
        var eventService = CreateEventService(context);
        var bookingService = CreateBookingService(eventService, bookingQueue, context);
        services.AddSingleton(_ => bookingQueue);
        services.AddScoped(_ => context);
        services.AddScoped(_ => eventService);
        services.AddScoped(_ => bookingService);

        return services.BuildServiceProvider();
    }
}
