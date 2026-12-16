namespace EventManager.Domain.Models.Exceptions;

public class InvalidCredentialsException() : Exception("Invalid credentials")
{
    public Dictionary<string, string[]> Errors { get; init; } = new()
    {
        [nameof(User.Login)] = ["Invalid credentials"]
    };
}
