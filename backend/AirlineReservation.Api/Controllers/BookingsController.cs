using AirlineReservation.Api.Data;
using AirlineReservation.Api.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class BookingsController : ControllerBase
{
    private readonly ReservationRepository repository;

    public BookingsController(ReservationRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> GetBookings()
    {
        return Ok(await repository.GetBookingsAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingDto>> GetBooking(int id)
    {
        var booking = await repository.GetBookingAsync(id);
        return booking is null ? NotFound() : Ok(booking);
    }

    [HttpPost]
    public async Task<ActionResult<BookingDto>> CreateBooking(CreateBookingRequest request)
    {
        try
        {
            var booking = await repository.CreateBookingAsync(request);
            return CreatedAtAction(nameof(GetBooking), new { id = booking.Id }, booking);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<BookingDto>> UpdateBooking(int id, UpdateBookingRequest request)
    {
        try
        {
            var updated = await repository.UpdateBookingAsync(id, request);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteBooking(int id)
    {
        var deleted = await repository.DeleteBookingAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
