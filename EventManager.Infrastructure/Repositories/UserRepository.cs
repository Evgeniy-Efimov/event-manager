using EventManager.Application.Repositories;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;
using EventManager.Infrastructure.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace EventManager.Infrastructure.Repositories;

public class UserRepository(AppDbContext context) : IUserRepository
{
    public async Task<User> GetAsync(Guid id, bool withBookings = false, CancellationToken cancellationToken = default)
    {
        var query = context.Users.AsQueryable();

        if (withBookings)
            query = query.Include(u => u.Bookings);

        return (await query.FirstOrDefaultAsync(u => u.Id == id, cancellationToken))
            ?? throw new NotFoundException($"User '{id}' not found");
    }

    public async Task<User?> GetAsync(string login, bool withBookings = false, bool allowNotFound = true, CancellationToken cancellationToken = default)
    {
        var query = context.Users.AsQueryable();

        if (withBookings)
            query = query.Include(u => u.Bookings);

        var user = await query.FirstOrDefaultAsync(u => u.Login == login, cancellationToken);

        if (user is null && !allowNotFound)
            throw new NotFoundException($"User '{login}' not found");

        return user;
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        return context.Users.AddAsync(user, cancellationToken).AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}
