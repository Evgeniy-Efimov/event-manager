using EventManager.Application.Models.DTO;
using EventManager.Application.Models.DTO.Booking;
using EventManager.Application.Models.DTO.Events;
using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Enums;
using EventManager.Domain.Models.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManager.WebApi.Controllers;

[Route("api/[controller]")]
public class EventsController(
    IEventService eventService,
    IBookingService bookingService,
    IHttpContextAccessor httpContextAccessor) : ApiControllerBase(httpContextAccessor)
{
    /// <summary>
    /// Get event by ID
    /// </summary>
    /// <param name="id">Event ID</param>
    /// <param name="cancellationToken"></param>
    /// <returns>EventDto</returns>
    [HttpGet("{id}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await eventService.GetAsync(id, cancellationToken));
    }

    /// <summary>
    /// Get events list page
    /// </summary>
    /// <param name="request">Events request</param>
    /// <param name="cancellationToken"></param>
    /// <returns>PaginatedResultDto of EventDto</returns>
    [HttpGet]
    [Produces("application/json")]
    [ProducesResponseType(typeof(PaginatedResultDto<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetList([FromQuery] EventsRequestDto request, CancellationToken cancellationToken)
    {
        return Ok(await eventService.GetListAsync(request, cancellationToken));
    }

    /// <summary>
    /// Create event
    /// </summary>
    /// <param name="eventDto">CreateEventDto</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Created event with status 201</returns>
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateEventDto eventDto, CancellationToken cancellationToken)
    {
        var created = await eventService.CreateAsync(eventDto, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Update event by ID
    /// </summary>
    /// <param name="id">Event ID</param>
    /// <param name="eventDto">UpdateEventDto</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Empty response with status 204</returns>
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("{id}")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEventDto eventDto, CancellationToken cancellationToken)
    {
        if (id != eventDto.Id)
        {
            throw new ValidationException(nameof(UpdateEventDto.Id), $"Event id mismatch, route: {id}, DTO: {eventDto.Id}");
        }

        await eventService.UpdateAsync(eventDto, cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Delete event by ID
    /// </summary>
    /// <param name="id">Event ID</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Empty response with status 204</returns>
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await eventService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Create booking for event
    /// </summary>
    /// <param name="id">Event ID</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Accepted 202 with booking ID and Location header</returns>
    [HttpPost("{id}/book")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBooking(Guid id, CancellationToken cancellationToken)
    {
        var created = await bookingService.CreateAsync(id, GetUser(), cancellationToken);
        Response.Headers.Location = Url.Action(
            nameof(BookingsController.GetById),
            "Bookings",
            new { id = created.Id },
            protocol: Request.Scheme);

        return Accepted(created);
    }
}
