using EventManager.Application.Constants;
using EventManager.Application.Extensions;
using EventManager.Application.Extensions.Mapping.Booking;
using EventManager.Application.Extensions.Mapping.Events;
using EventManager.Application.Models.DTO.Booking;
using EventManager.Application.Models.Queries;
using EventManager.Application.Repositories;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Enums;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;
using System.Security.Claims;

namespace EventManager.Application.Services;

public class BookingService(
    IBookingRepository bookingRepository,
    IQueue<Booking> queue,
    ILockProvider<Event> eventLock,
    IEventService eventService,
    IDateTimeProvider dateTimeProvider) : IBookingService
{
    public async Task<BookingDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return (await GetDomainAsync(id, cancellationToken)).ToDto();
    }

    private Task<Booking> GetDomainAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return bookingRepository.GetAsync(id, cancellationToken: cancellationToken);
    }

    public async ValueTask<IReadOnlyList<Booking>> GetPendingBookingsAsync(
        int? batchSize = null, CancellationToken cancellationToken = default)
    {
        batchSize ??= BookingConstants.DefaultPendingBatchSize;
        var batch = new List<Booking>();

        while (batch.Count < batchSize)
        {
            var booking = await queue.ReadAsync(cancellationToken);

            if (booking is null)
                break;

            batch.Add(booking);
        }

        return batch;
    }

    public async Task<BookingDto> CreateAsync(Guid eventId, ClaimsPrincipal claimsPrincipal, CancellationToken cancellationToken = default)
    {
        var userId = claimsPrincipal.GetId();
        var booking = new Booking(eventId, BookingStatus.Pending, userId, createdAt: dateTimeProvider.Now);

        await using (await eventLock.LockAsync(cancellationToken))
        {
            var @event = await eventService.GetDomainAsync(eventId, cancellationToken);

            if (dateTimeProvider.Now > @event.StartAt)
                throw new StartedEventBookingException();

            if (!@event.TryReserveSeats())
                throw new NoAvailableSeatsException();

            var (activeBookingsCount, _, _, _) = await bookingRepository.GetListAsync(
                new BookingsQuery(UserId: userId, Statuses: [BookingStatus.Confirmed, BookingStatus.Pending], EventStartAtAfter: dateTimeProvider.Now),
                cancellationToken);

            if (activeBookingsCount >= BookingConstants.MaxBookingsPerUser)
                throw new BookingLimitExceededException(BookingConstants.MaxBookingsPerUser);

            await bookingRepository.AddAsync(booking, cancellationToken);
            await queue.EnqueueAsync(booking, cancellationToken);
            await bookingRepository.SaveChangesAsync(cancellationToken);
        }

        return booking.ToDto();
    }

    public async Task<BookingDto> ConfirmAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var booking = await GetDomainAsync(id, cancellationToken);
        booking = Process(booking, [BookingStatus.Pending], (booking) => booking.Confirm(dateTimeProvider.Now));
        await bookingRepository.SaveChangesAsync(cancellationToken);

        return booking.ToDto();
    }

    public async Task<BookingDto> RejectAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var booking = await GetDomainAsync(id, cancellationToken);
        booking = Process(booking, [BookingStatus.Pending], (booking) => booking.Reject(dateTimeProvider.Now));

        await using (await eventLock.LockAsync(cancellationToken))
        {
            var @event = await eventService.GetDomainAsync(booking.EventId, cancellationToken);
            @event.ReleaseSeats();
            await bookingRepository.SaveChangesAsync(cancellationToken);
        }

        return booking.ToDto();
    }

    public async Task<BookingDto> CancelAsync(Guid id, ClaimsPrincipal claimsPrincipal, CancellationToken cancellationToken = default)
    {
        var booking = await GetDomainAsync(id, cancellationToken);
        booking = Process(booking, [BookingStatus.Pending, BookingStatus.Confirmed], (booking) => booking.Cancel(dateTimeProvider.Now));

        await using (await eventLock.LockAsync(cancellationToken))
        {
            var @event = await eventService.GetDomainAsync(booking.EventId, cancellationToken);

            if (claimsPrincipal.GetRole() != UserRole.Admin && booking.UserId != claimsPrincipal.GetId())
                throw new InsufficientPermissionsException();

            @event.ReleaseSeats();
            await bookingRepository.SaveChangesAsync(cancellationToken);
        }

        return booking.ToDto();
    }

    private static Booking Process(Booking booking, BookingStatus[] allowedStatuses, Action<Booking> process)
    {
        if (!allowedStatuses.Contains(booking.Status))
            throw new ValidationException(nameof(Booking.Status), $"Can't process booking in status '{booking.Status}'");

        process(booking);

        return booking;
    }
}
