using EventManager.IntegrationTests.Fixtures;
using EventManager.IntegrationTests.TestData;
using Microsoft.EntityFrameworkCore;

namespace EventManager.IntegrationTests;

public class UserBookingRelationshipTests(PostgreSqlContainerFixture fixture) : PostgreSqlTestBase(fixture)
{
    [Fact]
    public async Task DeleteBooking_ExistedUser_DoesNotDeleteRelatedUser()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var eventId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var user = UserDataBuilder.CreateUser();
        arrangeContext.Events.Add(EventDataBuilder.CreateEvent(id: eventId));
        arrangeContext.Users.Add(user);
        arrangeContext.Bookings.Add(BookingDataBuilder.CreateBooking(id: bookingId, eventId: eventId, userId: user.Id));
        await arrangeContext.SaveChangesAsync();
        using var actContext = CreateDbContext();

        // Act
        var existedBooking = await actContext.Bookings.FirstAsync(b => b.Id == bookingId);
        actContext.Bookings.Remove(existedBooking);
        await actContext.SaveChangesAsync();

        // Assert
        using var assertContext = CreateDbContext();
        var resultBookings = await assertContext.Bookings.ToListAsync();
        Assert.Empty(resultBookings);
        var resultUser = await assertContext.Users.FirstOrDefaultAsync(u => u.Id == user.Id);
        Assert.NotNull(resultUser);
        Assert.Equal(user.Id, resultUser.Id);
    }

    [Fact]
    public async Task DeleteUser_ExistedBooking_ThrowsDbUpdateException()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var eventId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var user = UserDataBuilder.CreateUser();
        arrangeContext.Events.Add(EventDataBuilder.CreateEvent(id: eventId));
        arrangeContext.Users.Add(user);
        arrangeContext.Bookings.Add(BookingDataBuilder.CreateBooking(id: bookingId, eventId: eventId, userId: user.Id));
        await arrangeContext.SaveChangesAsync();
        using var actContext = CreateDbContext();

        // Act
        var existedUser = await actContext.Users.FirstAsync(u => u.Id == user.Id);
        actContext.Users.Remove(existedUser);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => actContext.SaveChangesAsync());

        // Assert
        Assert.NotNull(exception);
        Assert.Contains("update or delete on table \"users\" violates RESTRICT setting of foreign key constraint " +
            "\"fk_bookings_users_user_id\" on table \"bookings\"", exception?.InnerException?.Message);
    }
}
