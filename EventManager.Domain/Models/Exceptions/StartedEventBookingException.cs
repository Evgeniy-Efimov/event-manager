namespace EventManager.Domain.Models.Exceptions;

public class StartedEventBookingException() : Exception("Event already started")
{
    public Dictionary<string, string[]> Errors { get; init; } = new()
    {
        [nameof(User.Login)] = ["Event already started"]
    };
}
