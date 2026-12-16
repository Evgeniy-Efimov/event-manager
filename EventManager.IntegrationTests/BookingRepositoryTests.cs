using EventManager.Application.Constants;
using EventManager.Application.Models.Queries;
using EventManager.Application.Repositories;
using EventManager.Domain.Enums;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;
using EventManager.Infrastructure.DbContexts;
using EventManager.IntegrationTests.Factories;
using EventManager.IntegrationTests.Fixtures;
using EventManager.IntegrationTests.TestData;
using Microsoft.EntityFrameworkCore;
using System.Collections;

namespace EventManager.IntegrationTests;

public class BookingRepositoryTests(PostgreSqlContainerFixture fixture) : PostgreSqlTestBase(fixture)
{
    private static IBookingRepository CreateBookingRepository(AppDbContext context) => ServiceFactory.CreateBookingRepository(context);

    [Fact]
    public async Task Create_NewBooking_Success()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var existedEvent = EventDataBuilder.CreateEvent();
        arrangeContext.Events.Add(existedEvent);
        var user = UserDataBuilder.CreateUser();
        arrangeContext.Users.Add(user);
        await arrangeContext.SaveChangesAsync();
        var newBooking = BookingDataBuilder.CreateBooking(eventId: existedEvent.Id, userId: user.Id);
        using var repositoryContext = CreateDbContext();
        var repository = CreateBookingRepository(repositoryContext);

        // Act
        await repository.AddAsync(newBooking);
        await repository.SaveChangesAsync();

        // Assert
        using var assertContext = CreateDbContext();
        var createdBooking = await assertContext.Bookings.FirstOrDefaultAsync(b => b.Id == newBooking.Id);
        Assert.NotNull(createdBooking);
        Assert.Equal(newBooking.EventId, createdBooking.EventId);
        Assert.Equal(user.Id, createdBooking.UserId);
    }

    [Fact]
    public async Task Create_BookingWithExistedId_ThrowsException()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var existedEvent = EventDataBuilder.CreateEvent();
        var user = UserDataBuilder.CreateUser();
        var existedBooking = BookingDataBuilder.CreateBooking(eventId: existedEvent.Id, userId: user.Id);
        arrangeContext.Events.Add(existedEvent);
        arrangeContext.Users.Add(user);
        arrangeContext.Bookings.Add(existedBooking);
        await arrangeContext.SaveChangesAsync();
        var newBooking = BookingDataBuilder.CreateBooking(id: existedBooking.Id, eventId: existedEvent.Id, userId: user.Id);
        using var repositoryContext = CreateDbContext();
        var repository = CreateBookingRepository(repositoryContext);

        // Act
        await repository.AddAsync(newBooking);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

        // Assert
        Assert.NotNull(exception);
        Assert.Contains("duplicate key value violates unique constraint \"pk_bookings\"", exception?.InnerException?.Message);
    }

    [Fact]
    public async Task Create_BookingForNotExistedEvent_ThrowsException()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var user = UserDataBuilder.CreateUser();
        arrangeContext.Users.Add(user);
        await arrangeContext.SaveChangesAsync();
        var newBooking = BookingDataBuilder.CreateBooking(eventId: Guid.NewGuid(), userId: user.Id);
        using var repositoryContext = CreateDbContext();
        var repository = CreateBookingRepository(repositoryContext);

        // Act
        await repository.AddAsync(newBooking);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

        // Assert
        Assert.NotNull(exception);
        Assert.Contains(
            "insert or update on table \"bookings\" violates foreign key constraint \"fk_bookings_events_event_id\"",
            exception?.InnerException?.Message);
    }

    [Fact]
    public async Task GetById_ExistedBooking_ReturnsBookingWithEvent()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var existedEvent = EventDataBuilder.CreateEvent();
        var user = UserDataBuilder.CreateUser();
        var existedBooking = BookingDataBuilder.CreateBooking(eventId: existedEvent.Id, userId: user.Id);
        arrangeContext.Events.Add(existedEvent);
        arrangeContext.Users.Add(user);
        arrangeContext.Bookings.Add(existedBooking);
        await arrangeContext.SaveChangesAsync();
        using var repositoryContext = CreateDbContext();
        var repository = CreateBookingRepository(repositoryContext);

        // Act
        var booking = await repository.GetAsync(existedBooking.Id, withEvent: true);

        // Assert
        Assert.NotNull(booking);
        Assert.Equal(existedBooking.Id, booking.Id);
        var @event = booking.Event;
        Assert.NotNull(@event);
        Assert.Equal(existedEvent.Id, @event.Id);
    }

    [Fact]
    public async Task GetById_NotExistedBooking_ThrowsException()
    {
        // Arrange
        var notExistedId = Guid.NewGuid();
        using var repositoryContext = CreateDbContext();
        var repository = CreateBookingRepository(repositoryContext);

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(() => repository.GetAsync(notExistedId));

        // Assert
        Assert.NotNull(exception);
        Assert.Contains($"Booking '{notExistedId}' not found", exception.Message);
    }

    [Fact]
    public async Task GetList_WithoutFilter_ReturnsAllEvents()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var user = UserDataBuilder.CreateUser();
        var @event = EventDataBuilder.CreateEvent();
        var existedBookings = new List<Booking>()
        {
            BookingDataBuilder.CreateBooking(@event.Id, user.Id),
            BookingDataBuilder.CreateBooking(@event.Id, user.Id),
            BookingDataBuilder.CreateBooking(@event.Id, user.Id),
            BookingDataBuilder.CreateBooking(@event.Id, user.Id),
            BookingDataBuilder.CreateBooking(@event.Id, user.Id)
        };
        await arrangeContext.Events.AddAsync(@event);
        await arrangeContext.Users.AddAsync(user);
        await arrangeContext.Bookings.AddRangeAsync(existedBookings);
        await arrangeContext.SaveChangesAsync();
        using var repositoryContext = CreateDbContext();
        var repository = CreateBookingRepository(repositoryContext);

        // Act
        var (totalCount, page, pageSize, results) = await repository.GetListAsync(new BookingsQuery());

        // Assert
        var bookings = results?.ToArray();
        Assert.NotNull(bookings);
        Assert.Equal(existedBookings.Count, bookings.Length);
        Assert.Equal(existedBookings.Select(e => e.Id).Order(), bookings.Select(e => e.Id).Order());
        Assert.Equal(existedBookings.Count, totalCount);
        Assert.Equal(PaginationConstants.DefaultPage, page);
        Assert.Equal(PaginationConstants.DefaultPageSize, pageSize);
    }

    public class GetList_FilterWithPagination_ReturnsExpected_TestData : IEnumerable<object[]>
    {
        public IEnumerator<object[]> GetEnumerator()
        {
            var now = DateTime.UtcNow;
            var existedUser = UserDataBuilder.CreateUser();
            var existedEvent = EventDataBuilder.CreateEvent(
                totalSeats: 50,
                availableSeats: 50,
                startAt: now.AddDays(1),
                endAt: now.AddDays(1).AddHours(1));
            var existedBookings = new List<Booking>();

            var bookingsStatusesCount = new Dictionary<BookingStatus, int>()
            {
                { BookingStatus.Confirmed, 3 },
                { BookingStatus.Cancelled, 5 },
                { BookingStatus.Rejected, 7 },
                { BookingStatus.Pending, 25 }
            };

            var idx = 0;

            foreach (var (status, count) in bookingsStatusesCount)
            {
                for (int i = 0; i < count; i++)
                {
                    var booking = BookingDataBuilder.CreateBooking(
                        id: Guid.Parse($"00000000-0000-0000-0000-{idx:D12}"),
                        userId: existedUser.Id,
                        eventId: existedEvent.Id,
                        status: status,
                        processedAt: now.AddMinutes(1 + idx),
                        createdAt: now.AddMinutes(idx));
                    existedBookings.Add(booking);
                    idx++;
                }
            }

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(),
                PaginationConstants.DefaultPage,
                PaginationConstants.DefaultPageSize,
                existedBookings
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(PaginationConstants.DefaultPageSize)
                    .Select(b => b.Id)
                    .ToArray(),
                existedBookings.Count
            };

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(UserId: existedUser.Id),
                PaginationConstants.DefaultPage,
                PaginationConstants.DefaultPageSize,
                existedBookings
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(PaginationConstants.DefaultPageSize)
                    .Select(b => b.Id)
                    .ToArray(),
                existedBookings.Count
            };

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(UserId: Guid.NewGuid()),
                PaginationConstants.DefaultPage,
                PaginationConstants.DefaultPageSize,
                Array.Empty<Booking>(),
                0
            };

            var statusesFilter = new BookingStatus[] { BookingStatus.Confirmed, BookingStatus.Cancelled };

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(Statuses: statusesFilter),
                PaginationConstants.DefaultPage,
                PaginationConstants.DefaultPageSize,
                existedBookings
                    .Where(b => statusesFilter.Contains(b.Status))
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(PaginationConstants.DefaultPageSize)
                    .Select(b => b.Id)
                    .ToArray(),
                bookingsStatusesCount[BookingStatus.Confirmed] + bookingsStatusesCount[BookingStatus.Cancelled]
            };

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(EventStartAtAfter: existedEvent.StartAt.AddSeconds(-1)),
                PaginationConstants.DefaultPage,
                PaginationConstants.DefaultPageSize,
                existedBookings
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(PaginationConstants.DefaultPageSize)
                    .Select(b => b.Id)
                    .ToArray(),
                existedBookings.Count
            };

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(EventStartAtAfter: existedEvent.StartAt),
                PaginationConstants.DefaultPage,
                PaginationConstants.DefaultPageSize,
                Array.Empty<Booking>(),
                0
            };

            var secondPage = 2;
            var secondPageSize = 15;

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(Page: secondPage, PageSize: secondPageSize),
                secondPage,
                secondPageSize,
                existedBookings
                    .OrderByDescending(b => b.CreatedAt)
                    .Skip((secondPage - 1) * secondPageSize)
                    .Take(secondPageSize)
                    .Select(b => b.Id)
                    .ToArray(),
                existedBookings.Count
            };

            var lastIncompletePage = 6;
            var lastIncompletePageSize = 7;

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(Page: lastIncompletePage, PageSize: lastIncompletePageSize),
                lastIncompletePage,
                lastIncompletePageSize,
                existedBookings
                    .OrderByDescending(b => b.CreatedAt)
                    .Skip((lastIncompletePage - 1) * lastIncompletePageSize)
                    .Take(lastIncompletePageSize)
                    .Select(b => b.Id)
                    .ToArray(),
                existedBookings.Count
            };

            var pageBeyondRange = 5;
            var pageBeyondRangeSize = 10;

            yield return new object[]
            {
                existedEvent,
                existedUser,
                existedBookings,
                new BookingsQuery(Page: pageBeyondRange, PageSize: pageBeyondRangeSize),
                pageBeyondRange,
                pageBeyondRangeSize,
                existedBookings
                    .OrderByDescending(b => b.CreatedAt)
                    .Skip((pageBeyondRange - 1) * pageBeyondRangeSize)
                    .Take(pageBeyondRangeSize)
                    .Select(b => b.Id)
                    .ToArray(),
                existedBookings.Count
            };
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Theory]
    [ClassData(typeof(GetList_FilterWithPagination_ReturnsExpected_TestData))]
    public async Task GetList_FilterWithPagination_ReturnsExpected(
        Event existedEvent, User existedUser, List<Booking> existedBookings, BookingsQuery query,
        int expectedPage, int expectedPageSize, Guid[] expectedIds, int expectedTotalCount)
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        await arrangeContext.Events.AddAsync(existedEvent);
        await arrangeContext.Users.AddAsync(existedUser);
        await arrangeContext.Bookings.AddRangeAsync(existedBookings);
        await arrangeContext.SaveChangesAsync();
        using var repositoryContext = CreateDbContext();
        var repository = CreateBookingRepository(repositoryContext);

        // Act
        var (totalCount, page, pageSize, results) = await repository.GetListAsync(query);

        // Assert
        var bookings = results?.ToArray();
        Assert.NotNull(bookings);
        Assert.Equal(expectedIds, bookings.Select(e => e.Id).ToArray());
        Assert.Equal(expectedTotalCount, totalCount);
        Assert.Equal(expectedPage, page);
        Assert.Equal(expectedPageSize, pageSize);
    }

    [Fact]
    public async Task SaveChanges_UpdateExistedBooking_Success()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var oldEvent = EventDataBuilder.CreateEvent();
        var newEvent = EventDataBuilder.CreateEvent();
        var user = UserDataBuilder.CreateUser();
        var bookingId = Guid.NewGuid();
        arrangeContext.Events.AddRange([oldEvent, newEvent]);
        arrangeContext.Users.Add(user);
        arrangeContext.Bookings.Add(BookingDataBuilder.CreateBooking(id: bookingId, eventId: oldEvent.Id, userId: user.Id));
        await arrangeContext.SaveChangesAsync();
        using var actContext = CreateDbContext();
        var repository = CreateBookingRepository(actContext);

        // Act
        var existedBooking = await actContext.Bookings.FirstAsync(b => b.Id == bookingId);
        existedBooking.EventId = newEvent.Id;
        await repository.SaveChangesAsync();

        // Assert
        using var assertContext = CreateDbContext();
        var updatedBooking = await assertContext.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId);
        Assert.NotNull(updatedBooking);
        Assert.Equal(newEvent.Id, updatedBooking.EventId);
    }
}
