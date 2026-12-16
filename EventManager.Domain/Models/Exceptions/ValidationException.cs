namespace EventManager.Domain.Models.Exceptions;

public class ValidationException : Exception
{
    public Dictionary<string, string[]> Errors { get; init; } = [];

    public ValidationException(string message, Dictionary<string, string[]> errors) : base(message)
    {
        Errors = errors;
    }

    public ValidationException(string key, string error) : base(error)
    {
        Errors = new Dictionary<string, string[]> { [key] = [error] };
    }
}
