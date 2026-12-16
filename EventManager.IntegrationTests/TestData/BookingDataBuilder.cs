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
        DateTime? processedAt = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
    {
        return new Booking(
            eventId: eventId,
            id: id,
            userId: userId,
            status: status ?? BookingStatus.Confirmed,
            processedAt: processedAt ?? DateTime.UtcNow)
        {
            CreatedAt = createdAt ?? DateTime.UtcNow,
            UpdatedAt = updatedAt ?? createdAt ?? DateTime.UtcNow
        };
    }
}
