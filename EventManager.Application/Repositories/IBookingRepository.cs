using EventManager.Application.Models.Queries;
using EventManager.Domain.Models;

namespace EventManager.Application.Repositories;

public interface IBookingRepository
{
    Task<Booking> GetAsync(Guid id, bool withEvent = false, CancellationToken cancellationToken = default);
    Task<(int TotalCount, int Page, int PageSize, IEnumerable<Booking> Results)> GetListAsync(BookingsQuery bookingsQuery, CancellationToken cancellationToken = default);
    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
