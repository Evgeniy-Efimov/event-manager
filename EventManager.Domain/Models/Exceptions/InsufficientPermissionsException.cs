namespace EventManager.Domain.Models.Exceptions;

public class InsufficientPermissionsException() : Exception("Insufficient permissions to perform this operation")
{
}
