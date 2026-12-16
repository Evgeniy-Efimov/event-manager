using EventManager.Application.Models.DTO.Booking;
using EventManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EventManager.WebApi.Controllers;

[Route("api/[controller]")]
public class BookingsController(IBookingService bookingService, IHttpContextAccessor httpContextAccessor) : ApiControllerBase(httpContextAccessor)
{
    /// <summary>
    /// Get booking by ID
    /// </summary>
    /// <param name="id">Booking ID</param>
    /// <param name="cancellationToken"></param>
    /// <returns>BookingDto</returns>
    [HttpGet("{id}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await bookingService.GetAsync(id, cancellationToken));
    }

    /// <summary>
    /// Cancel booking by ID
    /// </summary>
    /// <param name="id">Booking ID</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Empty response with status 204</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await bookingService.CancelAsync(id, GetUser(), cancellationToken);

        return NoContent();
    }
}
