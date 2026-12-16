using EventManager.Application.Models.DTO.Events;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;

namespace EventManager.Application.Extensions.Mapping.Events;

public static class CreateEventDtoMappingExtensions
{
    public static Event ToDomain(this CreateEventDto eventDto, DateTime createdAt)
    {
        return new Event(
            eventDto.Title,
            eventDto.Description,
            eventDto.StartAt ?? throw new ValidationException(nameof(Event.StartAt), "StartAt required"),
            eventDto.EndAt ?? throw new ValidationException(nameof(Event.EndAt), "EndAt required"),
            eventDto.TotalSeats ?? throw new ValidationException(nameof(Event.TotalSeats), "TotalSeats required"),
            createdAt: createdAt);
    }
}
