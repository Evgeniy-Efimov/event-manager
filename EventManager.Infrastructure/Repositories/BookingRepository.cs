using EventManager.Application.Models.Queries;
using EventManager.Application.Repositories;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;
using EventManager.Infrastructure.DbContexts;
using EventManager.Infrastructure.Extensions.Queries;
using Microsoft.EntityFrameworkCore;

namespace EventManager.Infrastructure.Repositories;

public class BookingRepository(AppDbContext context) : IBookingRepository
{
    public async Task<Booking> GetAsync(Guid id, bool withEvent = false, CancellationToken cancellationToken = default)
    {
        var query = context.Bookings.AsQueryable();

        if (withEvent)
            query = query.Include(b => b.Event);

        return (await query.FirstOrDefaultAsync(b => b.Id == id, cancellationToken))
            ?? throw new NotFoundException($"Booking '{id}' not found");
    }

    public async Task<(int TotalCount, int Page, int PageSize, IEnumerable<Booking> Results)> GetListAsync(
        BookingsQuery bookingsQuery, CancellationToken cancellationToken = default)
    {
        var query = context.Bookings.AsNoTracking().ApplyFilters(bookingsQuery);
        var (page, pageSize, pageQuery) = query.ApplySorting().GetPage(bookingsQuery.Page, bookingsQuery.PageSize);

        return (await query.CountAsync(cancellationToken), page, pageSize, await pageQuery.ToListAsync(cancellationToken));
    }

    public Task AddAsync(Booking booking, CancellationToken cancellationToken = default)
    {
        return context.Bookings.AddAsync(booking, cancellationToken).AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}
