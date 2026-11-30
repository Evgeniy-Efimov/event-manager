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
            eventDto.StartAt ?? throw new ValidationException("StartAt required"),
            eventDto.EndAt ?? throw new ValidationException("EndAt required"),
            eventDto.TotalSeats ?? throw new ValidationException("TotalSeats required"),
            createdAt: createdAt);
    }
}
