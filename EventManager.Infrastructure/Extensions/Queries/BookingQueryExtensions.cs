using EventManager.Application.Models.Queries;
using EventManager.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManager.Infrastructure.Extensions.Queries;

public static class BookingQueryExtensions
{
    public static IQueryable<Booking> ApplyFilters(this IQueryable<Booking> query, BookingsQuery bookingsQuery)
    {
        if (bookingsQuery.UserId is not null)
            query = query.Where(b => b.UserId == bookingsQuery.UserId);

        if (bookingsQuery.Statuses is not null && bookingsQuery.Statuses.Length > 0)
            query = query.Where(b => bookingsQuery.Statuses.Contains(b.Status));

        if (bookingsQuery.EventStartAtAfter.HasValue)
            query = query.Where(b => b.Event.StartAt > bookingsQuery.EventStartAtAfter.Value);

        return query;
    }

    public static IQueryable<Booking> ApplySorting(this IQueryable<Booking> query)
    {
        return query.OrderByDescending(b => b.CreatedAt);
    }
}
