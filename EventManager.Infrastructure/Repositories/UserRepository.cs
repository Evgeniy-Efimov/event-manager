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
}
