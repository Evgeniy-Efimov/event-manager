namespace EventManager.Domain.Models.Exceptions;

public class BookingLimitExceededException(int limit) : Exception($"Booking limit '{limit}' exceeded")
{
}
