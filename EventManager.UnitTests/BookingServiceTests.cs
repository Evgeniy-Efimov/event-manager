using EventManager.Application.Constants;
using EventManager.Application.Models.DTO.Booking;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Enums;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;
using EventManager.UnitTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace EventManager.UnitTests;

public class BookingServiceTests(BookingServiceFixture fixture) : IClassFixture<BookingServiceFixture>
{
    private Mock<IDateTimeProvider> DateTimeProviderMock => fixture.DateTimeProviderMock;
    private IBookingService BookingService => fixture.CreateBookingService();
    private IEventService EventService => fixture.CreateEventService();
    private static Event[] TestEvents => BaseFixture.TestEvents;
    private static Booking[] TestBookings => BaseFixture.TestBookings;
    private static readonly ClaimsPrincipal AdminPrincipal = BaseFixture.CreateClaimsPrincipal(BaseFixture.Admin);
    private static readonly ClaimsPrincipal UserPrincipal = BaseFixture.CreateClaimsPrincipal(BaseFixture.User);
    private static readonly ClaimsPrincipal FirstUserWithoutBookingsPrincipal = BaseFixture.CreateClaimsPrincipal(BaseFixture.FirstUserWithoutBookings);
    private static readonly ClaimsPrincipal SecondUserWithoutBookingsPrincipal = BaseFixture.CreateClaimsPrincipal(BaseFixture.SecondUserWithoutBookings);

    [Fact]
    public async Task Create_ExistedEvent_ReturnsPending()
    {
        // Arrange
        var createdAt = DateTime.UtcNow;
        DateTimeProviderMock.Setup(p => p.Now).Returns(createdAt);
        var eventId = TestEvents.First().Id;

        // Act
        var result = await BookingService.CreateAsync(eventId, UserPrincipal);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(eventId, result.EventId);
        Assert.Equal(BookingStatus.Pending.ToString(), result.Status);
        Assert.Null(result.ProcessedAt);
        Assert.Equal(createdAt, result.CreatedAt);
        Assert.Equal(createdAt, result.UpdatedAt);
    }

    [Fact]
    public async Task Create_ExistedEvent_ReduceAvailableSeats()
    {
        // Arrange
        var @event = TestEvents.First();
        var availableSeats = @event.AvailableSeats;
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);

        // Act
        _ = await bookingService.CreateAsync(@event.Id, UserPrincipal);

        // Assert
        var updatedEvent = await eventService.GetAsync(@event.Id);
        Assert.Equal(--availableSeats, updatedEvent.AvailableSeats);
    }

    [Fact]
    public async Task Create_OneEventMultipleBooking_ReturnsUniqueIds()
    {
        // Arrange
        var repetitions = 5;
        var eventId = TestEvents.First().Id;

        // Act
        var results = new List<BookingDto>();

        for (var i = 0; i < repetitions; i++)
            results.Add(await BookingService.CreateAsync(eventId, UserPrincipal));

        // Assert
        var uniqueIds = results.Select(r => r.Id).Distinct().ToArray();
        Assert.Equal(repetitions, results.Count);
        Assert.Equal(repetitions, uniqueIds.Length);
    }

    [Fact]
    public async Task Create_MultipleBooking_QueueReturnsAllPending()
    {
        // Arrange
        var bookingService = fixture.CreateBookingService();
        var bookingsCount = BookingConstants.DefaultPendingBatchSize;
        var eventId = TestEvents.First().Id;
        var createdBookings = new List<BookingDto>();

        for (var i = 0; i < bookingsCount; i++)
            createdBookings.Add(await bookingService.CreateAsync(eventId, FirstUserWithoutBookingsPrincipal));

        // Act
        var results = await bookingService.GetPendingBookingsAsync();

        // Assert
        Assert.Equal(bookingsCount, results.Count);
        Assert.Equal(createdBookings.Select(b => b.Id).Order(), results.Select(r => r.Id).Order());
        Assert.All(results, r => Assert.Equal(BookingStatus.Pending, r.Status));
    }

    [Fact]
    public async Task Create_MultipleBooking_ReduceSeatsByOneUntilError()
    {
        // Arrange
        var eventId = Guid.Parse("c3d4e5f6-a7b8-4c9d-0e1f-2a3b4c5d6e7f");
        var @event = TestEvents.First(e => e.Id == eventId);
        var bookingsCount = @event.AvailableSeats;
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);
        var availableSeatsList = new List<int>();

        // Act
        for (var i = 0; i < bookingsCount; i++)
        {
            await bookingService.CreateAsync(@event.Id, FirstUserWithoutBookingsPrincipal);
            availableSeatsList.Add((await eventService.GetAsync(@event.Id)).AvailableSeats);
        }

        var exception = await Assert.ThrowsAsync<NoAvailableSeatsException>(
            () => bookingService.CreateAsync(@event.Id, FirstUserWithoutBookingsPrincipal));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal("No available seats for this event", exception.Message);
        Assert.Equal(0, availableSeatsList.Last());
        Assert.Equal(Enumerable.Range(0, bookingsCount).Reverse(), availableSeatsList);
    }

    [Fact]
    public async Task Create_EventAlreadyStarted_ThrowsStartedEventBookingException()
    {
        // Arrange
        var eventId = Guid.Parse("c5d6e7f8-a9b0-4c1d-2e3f-4a5b6c7d8e9f");

        // Act
        var exception = await Assert.ThrowsAsync<StartedEventBookingException>(() => BookingService.CreateAsync(eventId, UserPrincipal));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal("Event already started", exception.Message);
    }

    [Fact]
    public async Task Create_TooManyBookingsForUser_ThrowsBookingLimitExceededException()
    {
        // Arrange
        var eventId = Guid.Parse("d4e5f6a7-b8c9-4d0e-1f2a-3b4c5d6e7f8a");
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);

        // Act
        for (var i = 0; i < BookingConstants.MaxBookingsPerUser; i++)
        {
            _ = await bookingService.CreateAsync(eventId, FirstUserWithoutBookingsPrincipal);
        }

        var exception = await Assert.ThrowsAsync<BookingLimitExceededException>(
            () => bookingService.CreateAsync(eventId, FirstUserWithoutBookingsPrincipal));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Booking limit '{BookingConstants.MaxBookingsPerUser}' exceeded", exception.Message);
    }

    [Fact]
    public async Task Create_TwoUsersBookToPersonalLimit_CreatesWithoutException()
    {
        // Arrange
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);
        var eventId = Guid.Parse("d4e5f6a7-b8c9-4d0e-1f2a-3b4c5d6e7f8a");
        var @event = await eventService.GetAsync(eventId);

        // Act
        for (var i = 0; i < BookingConstants.MaxBookingsPerUser; i++)
        {
            _ = await bookingService.CreateAsync(eventId, FirstUserWithoutBookingsPrincipal);
            _ = await bookingService.CreateAsync(eventId, SecondUserWithoutBookingsPrincipal);
        }

        // Assert
        var updatedEvent = await eventService.GetAsync(eventId);
        Assert.Equal(@event.AvailableSeats - BookingConstants.MaxBookingsPerUser * 2, updatedEvent.AvailableSeats);
    }

    [Fact]
    public async Task Create_NoAvailableSeats_ThrowsNoAvailableSeatsException()
    {
        // Arrange
        var eventId = Guid.Parse("b4c5d6e7-f8a9-4b0c-1d2e-3f4a5b6c7d8e");

        // Act
        var exception = await Assert.ThrowsAsync<NoAvailableSeatsException>(() => BookingService.CreateAsync(eventId, UserPrincipal));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal("No available seats for this event", exception.Message);
    }

    [Fact]
    public async Task Create_EventNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var eventId = Guid.NewGuid();

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(() => BookingService.CreateAsync(eventId, UserPrincipal));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Event '{eventId}' not found", exception.Message);
    }

    [Fact]
    public async Task Create_DeletedEvent_ThrowsNotFoundException()
    {
        // Arrange
        var eventId = TestEvents.First().Id;
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);

        // Act
        await eventService.DeleteAsync(eventId);
        var exception = await Assert.ThrowsAsync<NotFoundException>(() => bookingService.CreateAsync(eventId, UserPrincipal));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Event '{eventId}' not found", exception.Message);
    }

    [Fact]
    public async Task Create_ConcurrentBookings_ReturnUniqueIds()
    {
        // Arrange
        var eventId = Guid.Parse("c3d4e5f6-a7b8-4c9d-0e1f-2a3b4c5d6e7f");
        var @event = TestEvents.First(e => e.Id == eventId);
        var createdBookings = new ConcurrentBag<BookingDto>();
        var serviceProvider = fixture.CreateServiceProvider();
        var eventService = serviceProvider.GetRequiredService<IEventService>();
        var tasks = Enumerable.Range(0, @event.AvailableSeats)
            .Select(t => Task.Run(async () =>
            {
                using var scope = serviceProvider.CreateScope();
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                createdBookings.Add(await bookingService.CreateAsync(eventId, FirstUserWithoutBookingsPrincipal));
            }));

        // Act
        await Task.WhenAll(tasks);

        // Assert
        var updatedEvent = await eventService.GetAsync(eventId);
        Assert.Equal(0, updatedEvent.AvailableSeats);
        var uniqueIds = createdBookings.Select(r => r.Id).Distinct().ToArray();
        Assert.Equal(createdBookings.Count, uniqueIds.Length);
    }

    [Fact]
    public async Task Create_ConcurrentBookings_HandleOverflow()
    {
        // Arrange
        var eventId = Guid.Parse("c3d4e5f6-a7b8-4c9d-0e1f-2a3b4c5d6e7f");
        var @event = TestEvents.First(e => e.Id == eventId);
        var availableSeats = @event.AvailableSeats;
        var overbookingCount = 5;
        var createdBookings = new ConcurrentBag<BookingDto>();
        var exceptions = new ConcurrentBag<Exception>();
        var serviceProvider = fixture.CreateServiceProvider();
        var eventService = serviceProvider.GetRequiredService<IEventService>();
        var tasks = Enumerable.Range(0, availableSeats + overbookingCount)
            .Select(t => Task.Run(async () =>
            {
                try
                {
                    using var scope = serviceProvider.CreateScope();
                    var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                    createdBookings.Add(await bookingService.CreateAsync(eventId, FirstUserWithoutBookingsPrincipal));
                }
                catch (Exception ex)
                {
                    exceptions.Add(ex);
                }
            }));

        // Act
        await Task.WhenAll(tasks);

        // Assert
        var updatedEvent = await eventService.GetAsync(eventId);
        Assert.Equal(0, updatedEvent.AvailableSeats);
        Assert.Equal(availableSeats, createdBookings.Count);
        Assert.Equal(overbookingCount, exceptions.Count);
        Assert.All(exceptions, (ex) => Assert.IsType<NoAvailableSeatsException>(ex));
    }

    [Fact]
    public async Task GetById_ExistedBooking_ReturnsBooking()
    {
        // Arrange
        var existedBooking = TestBookings.First();

        // Act
        var result = await BookingService.GetAsync(existedBooking.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(existedBooking.Id, result.Id);
        Assert.Equal(existedBooking.Status.ToString(), result.Status);
        Assert.Equal(existedBooking.ProcessedAt, result.ProcessedAt);
        Assert.Equal(existedBooking.CreatedAt, result.CreatedAt);
        Assert.Equal(existedBooking.UpdatedAt, result.UpdatedAt);
    }

    [Fact]
    public async Task GetById_NotExistedBooking_ThrowsNotFoundException()
    {
        // Arrange
        var notExistedId = Guid.NewGuid();

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(() => BookingService.GetAsync(notExistedId));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Booking '{notExistedId}' not found", exception.Message);
    }

    [Fact]
    public async Task GetById_ConfirmedBooking_ReturnsConfirmed()
    {
        // Arrange
        var pedningBookingId = Guid.Parse("3f8a1c2e-9b4d-4e6a-8f1b-2c7d5e9a0b3f");
        var bookingService = BookingService;

        // Act
        var pedningBooking = await bookingService.GetAsync(pedningBookingId);
        await bookingService.ConfirmAsync(pedningBookingId);
        var confirmedBooking = await bookingService.GetAsync(pedningBookingId);

        // Assert
        Assert.NotNull(pedningBooking);
        Assert.Equal(BookingStatus.Pending.ToString(), pedningBooking.Status);
        Assert.NotNull(confirmedBooking);
        Assert.Equal(BookingStatus.Confirmed.ToString(), confirmedBooking.Status);
    }

    [Fact]
    public async Task GetById_RejectedBooking_ReturnsRejected()
    {
        // Arrange
        var pedningBookingId = Guid.Parse("3f8a1c2e-9b4d-4e6a-8f1b-2c7d5e9a0b3f");
        var bookingService = BookingService;

        // Act
        var pedningBooking = await bookingService.GetAsync(pedningBookingId);
        await bookingService.RejectAsync(pedningBookingId);
        var rejectedBooking = await bookingService.GetAsync(pedningBookingId);

        // Assert
        Assert.NotNull(pedningBooking);
        Assert.Equal(BookingStatus.Pending.ToString(), pedningBooking.Status);
        Assert.NotNull(rejectedBooking);
        Assert.Equal(BookingStatus.Rejected.ToString(), rejectedBooking.Status);
    }

    [Fact]
    public async Task Confirm_ExistedPendingBooking_ReturnsConfirmed()
    {
        // Arrange
        var processedAt = DateTime.UtcNow;
        DateTimeProviderMock.Setup(p => p.Now).Returns(processedAt);
        var existedBooking = TestBookings.First();

        // Act
        var result = await BookingService.ConfirmAsync(existedBooking.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(existedBooking.Id, result.Id);
        Assert.Equal(BookingStatus.Confirmed.ToString(), result.Status);
        Assert.Equal(processedAt, result.ProcessedAt);
        Assert.Equal(existedBooking.CreatedAt, result.CreatedAt);
        Assert.Equal(processedAt, result.UpdatedAt);
    }

    [Fact]
    public async Task Confirm_NotExistedBooking_ThrowsNotFoundException()
    {
        // Arrange
        var notExistedId = Guid.NewGuid();

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(() => BookingService.ConfirmAsync(notExistedId));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Booking '{notExistedId}' not found", exception.Message);
    }

    [Fact]
    public async Task Confirm_NonPendingBooking_ThrowsValidationException()
    {
        // Arrange
        var notPendingBooking = TestBookings.Single(b => b.Id == Guid.Parse("9a6c3e8b-5d1f-4b7a-2c9e-4f8b1d6a3c57"));

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(() => BookingService.ConfirmAsync(notPendingBooking.Id));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Can't process booking in status '{notPendingBooking.Status}'", exception.Message);
    }

    [Fact]
    public async Task Reject_ExistedPendingBooking_IncreaseAvailableSeats()
    {
        // Arrange
        var eventId = Guid.Parse("d0e1f2a3-b4c5-4d6e-7f8a-9b0c1d2e3f4a");
        var bookingId = Guid.Parse("4c7f2a9e-6d1b-4e8a-3f5c-9b2e7d1a4f83");
        var @event = TestEvents.First(e => e.Id == eventId);
        var availableSeats = @event.AvailableSeats;
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);

        // Act
        var result = await bookingService.RejectAsync(bookingId);

        // Assert
        var updatedEvent = await eventService.GetAsync(eventId);
        Assert.Equal(++availableSeats, updatedEvent.AvailableSeats);
    }

    [Fact]
    public async Task Reject_NoAvailableSeats_AllowsCreateBooking()
    {
        // Arrange
        var eventId = Guid.Parse("b4c5d6e7-f8a9-4b0c-1d2e-3f4a5b6c7d8e");
        var bookingId = Guid.Parse("c4d8f1a6-3e7b-4c2d-8a5f-1b9e6d3c7a20");
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);

        // Act
        _ = await bookingService.RejectAsync(bookingId);
        var newBooking = await bookingService.CreateAsync(eventId, UserPrincipal);

        // Assert
        var updatedEvent = await eventService.GetAsync(eventId);
        Assert.Equal(0, updatedEvent.AvailableSeats);
        Assert.NotEqual(newBooking.Id, bookingId);
    }

    [Fact]
    public async Task Reject_ExistedPendingBooking_ReturnsRejected()
    {
        // Arrange
        var processedAt = DateTime.UtcNow;
        DateTimeProviderMock.Setup(p => p.Now).Returns(processedAt);
        var existedBooking = TestBookings.First();

        // Act
        var result = await BookingService.RejectAsync(existedBooking.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(existedBooking.Id, result.Id);
        Assert.Equal(BookingStatus.Rejected.ToString(), result.Status);
        Assert.Equal(processedAt, result.ProcessedAt);
        Assert.Equal(existedBooking.CreatedAt, result.CreatedAt);
        Assert.Equal(processedAt, result.UpdatedAt);
    }

    [Fact]
    public async Task Reject_NotExistedBooking_ThrowsNotFoundException()
    {
        // Arrange
        var notExistedId = Guid.NewGuid();

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(() => BookingService.RejectAsync(notExistedId));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Booking '{notExistedId}' not found", exception.Message);
    }

    [Fact]
    public async Task Reject_NotPendingBooking_ThrowsValidationException()
    {
        // Arrange
        var notPendingBooking = TestBookings.Single(b => b.Id == Guid.Parse("9a6c3e8b-5d1f-4b7a-2c9e-4f8b1d6a3c57"));

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(() => BookingService.RejectAsync(notPendingBooking.Id));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Can't process booking in status '{notPendingBooking.Status}'", exception.Message);
    }

    [Theory]
    [InlineData("b4c5d6e7-f8a9-4b0c-1d2e-3f4a5b6c7d8e", "c4d8f1a6-3e7b-4c2d-8a5f-1b9e6d3c7a20", BookingStatus.Pending)]
    [InlineData("e5f6a7b8-c9d0-4e1f-2a3b-4c5d6e7f8a9b", "1e5b9d2c-7a4f-4e8b-3d6c-9f2a5b8d1e74", BookingStatus.Confirmed)]
    public async Task Cancel_AllowedStatusByCreatorUser_IncreaseAvailableSeats(string stringEventId, string stringBookingId, BookingStatus bookingStatus)
    {
        // Arrange
        var eventId = Guid.Parse(stringEventId);
        var bookingId = Guid.Parse(stringBookingId);
        var @event = TestEvents.First(e => e.Id == eventId);
        var availableSeats = @event.AvailableSeats;
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);
        var booking = await bookingService.GetAsync(bookingId);

        // Act
        var result = await bookingService.CancelAsync(bookingId, UserPrincipal);

        // Assert
        var updatedEvent = await eventService.GetAsync(eventId);
        Assert.Equal(++availableSeats, updatedEvent.AvailableSeats);
        var updatedBooking = await bookingService.GetAsync(bookingId);
        Assert.Equal(bookingStatus.ToString(), booking.Status);
        Assert.Equal(BookingStatus.Cancelled.ToString(), updatedBooking.Status);
    }

    [Theory]
    [InlineData("b4c5d6e7-f8a9-4b0c-1d2e-3f4a5b6c7d8e", "c4d8f1a6-3e7b-4c2d-8a5f-1b9e6d3c7a20", BookingStatus.Pending)]
    [InlineData("e5f6a7b8-c9d0-4e1f-2a3b-4c5d6e7f8a9b", "1e5b9d2c-7a4f-4e8b-3d6c-9f2a5b8d1e74", BookingStatus.Confirmed)]
    public async Task Cancel_AllowedStatusByAdmin_IncreaseAvailableSeats(string stringEventId, string stringBookingId, BookingStatus bookingStatus)
    {
        // Arrange
        var eventId = Guid.Parse(stringEventId);
        var bookingId = Guid.Parse(stringBookingId);
        var @event = TestEvents.First(e => e.Id == eventId);
        var availableSeats = @event.AvailableSeats;
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);
        var booking = await bookingService.GetAsync(bookingId);

        // Act
        var result = await bookingService.CancelAsync(bookingId, AdminPrincipal);

        // Assert
        var updatedEvent = await eventService.GetAsync(eventId);
        Assert.Equal(++availableSeats, updatedEvent.AvailableSeats);
        var updatedBooking = await bookingService.GetAsync(bookingId);
        Assert.Equal(bookingStatus.ToString(), booking.Status);
        Assert.Equal(BookingStatus.Cancelled.ToString(), updatedBooking.Status);
    }

    [Fact]
    public async Task Cancel_ByOtherUser_ThrowsInsufficientPermissionsException()
    {
        // Arrange
        var eventId = Guid.Parse("b4c5d6e7-f8a9-4b0c-1d2e-3f4a5b6c7d8e");
        var bookingId = Guid.Parse("c4d8f1a6-3e7b-4c2d-8a5f-1b9e6d3c7a20");
        var @event = TestEvents.First(e => e.Id == eventId);
        var availableSeats = @event.AvailableSeats;
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);

        // Act
        var exception = await Assert.ThrowsAsync<InsufficientPermissionsException>(
            () => bookingService.CancelAsync(bookingId, FirstUserWithoutBookingsPrincipal));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal("Insufficient permissions to perform this operation", exception.Message);
    }

    [Theory]
    [InlineData("f6a7b8c9-d0e1-4f2a-3b4c-5d6e7f8a9b0c", "6d3f8a1e-2c9b-4a5d-7e1f-3b8c6a9d2f45", BookingStatus.Rejected)]
    [InlineData("c9d0e1f2-a3b4-4c5d-6e7f-8a9b0c1d2e3f", "8e1d6b3f-5a9c-4d2e-7b4a-1c8f3e6d9b52", BookingStatus.Cancelled)]
    public async Task Cancel_NotAllowedStatusByCreatorUser_ThrowsValidationException(string stringEventId, string stringBookingId, BookingStatus bookingStatus)
    {
        // Arrange
        var eventId = Guid.Parse(stringEventId);
        var bookingId = Guid.Parse(stringBookingId);
        var @event = TestEvents.First(e => e.Id == eventId);
        var availableSeats = @event.AvailableSeats;
        var eventService = EventService;
        var bookingService = fixture.CreateBookingService(eventService);
        var booking = await bookingService.GetAsync(bookingId);

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(() => bookingService.CancelAsync(bookingId, UserPrincipal));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal($"Can't process booking in status '{bookingStatus}'", exception.Message);
        var updatedEvent = await eventService.GetAsync(eventId);
        Assert.Equal(availableSeats, updatedEvent.AvailableSeats);
        var updatedBooking = await bookingService.GetAsync(bookingId);
        Assert.Equal(bookingStatus.ToString(), updatedBooking.Status);
    }
}
