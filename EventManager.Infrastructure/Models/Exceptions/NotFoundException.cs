namespace EventManager.Infrastructure.Models.Exceptions;

public class NotFoundException(string message) : Exception(message)
{
}
