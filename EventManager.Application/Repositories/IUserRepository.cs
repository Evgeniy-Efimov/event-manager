using EventManager.Domain.Models;

namespace EventManager.Application.Repositories;

public interface IUserRepository
{
    Task<User> GetAsync(Guid id, bool withBookings = false, CancellationToken cancellationToken = default);
    Task<User?> GetAsync(string login, bool withBookings = false, bool allowNotFound = true, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
