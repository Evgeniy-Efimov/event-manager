using EventManager.Application.Repositories;
using EventManager.Infrastructure.DbContexts;
using EventManager.Infrastructure.Repositories;

namespace EventManager.IntegrationTests.Factories;

public static class ServiceFactory
{
    public static IEventRepository CreateEventRepository(AppDbContext context) => new EventRepository(context);
    public static IBookingRepository CreateBookingRepository(AppDbContext context) => new BookingRepository(context);
    public static IUserRepository CreateUserRepository(AppDbContext context) => new UserRepository(context);
}
