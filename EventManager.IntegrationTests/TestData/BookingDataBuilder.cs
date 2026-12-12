using EventManager.Domain.Enums;
using EventManager.Domain.Models;

namespace EventManager.IntegrationTests.TestData;

public static class BookingDataBuilder
{
    public static Booking CreateBooking(
        Guid eventId,
        Guid userId,
        Guid? id = null,
        BookingStatus? status = null,
        DateTime? processedAt = null)
    {
        return new Booking(
            eventId: eventId,
            id: id,
            userId: userId,
            status: status ?? BookingStatus.Confirmed,
            processedAt: processedAt ?? DateTime.UtcNow);
    }
}
