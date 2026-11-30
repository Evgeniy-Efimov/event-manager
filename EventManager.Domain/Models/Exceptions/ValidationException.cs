namespace EventManager.Domain.Models.Exceptions;

public class ValidationException(string message) : Exception(message)
{
}
