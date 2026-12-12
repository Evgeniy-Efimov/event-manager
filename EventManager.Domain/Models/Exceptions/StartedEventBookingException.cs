namespace EventManager.Domain.Models.Exceptions;

public class StartedEventBookingException() : Exception("Event already started")
{
}
