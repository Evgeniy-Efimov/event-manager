using EventManager.Domain.Models;

namespace EventManager.Application.Repositories;

public interface IUserRepository
{
    Task<User> GetAsync(Guid id, bool withBookings = false, CancellationToken cancellationToken = default);
}
