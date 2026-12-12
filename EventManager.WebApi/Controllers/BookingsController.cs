using EventManager.Application.Models.DTO.Booking;
using EventManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EventManager.WebApi.Controllers;

[Route("api/[controller]")]
public class BookingsController(IBookingService bookingService, IHttpContextAccessor httpContextAccessor) : BaseController(httpContextAccessor)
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
}
