using EventManager.Application.Models.Queries;
using EventManager.Application.Repositories;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;
using EventManager.Infrastructure.DbContexts;
using EventManager.Infrastructure.Extensions.Queries;
using Microsoft.EntityFrameworkCore;

namespace EventManager.Infrastructure.Repositories;

public class EventRepository(AppDbContext context) : IEventRepository
{
    public async Task<Event> GetAsync(Guid id, bool withBookings = false, CancellationToken cancellationToken = default)
    {
        var query = context.Events.AsQueryable();

        if (withBookings)
            query = query.Include(e => e.Bookings);

        return (await query.FirstOrDefaultAsync(e => e.Id == id, cancellationToken))
            ?? throw new NotFoundException($"Event '{id}' not found");
    }

    public async Task<(int TotalCount, int Page, int PageSize, IEnumerable<Event> Results)> GetListAsync(
        EventsQuery eventsQuery, CancellationToken cancellationToken = default)
    {
        var query = context.Events.AsNoTracking().ApplyFilters(eventsQuery);
        var (page, pageSize, pageQuery) = query.ApplySorting().GetPage(eventsQuery.Page, eventsQuery.PageSize);

        return (await query.CountAsync(cancellationToken), page, pageSize, await pageQuery.ToListAsync(cancellationToken));
    }

    public Task AddAsync(Event @event, CancellationToken cancellationToken = default)
    {
        return context.Events.AddAsync(@event, cancellationToken).AsTask();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existedEvent = await GetAsync(id, cancellationToken: cancellationToken);
        context.Events.Remove(existedEvent);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}
