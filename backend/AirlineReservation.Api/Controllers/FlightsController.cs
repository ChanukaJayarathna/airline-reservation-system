using AirlineReservation.Api.Data;
using AirlineReservation.Api.Dtos;
using AirlineReservation.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class FlightsController : ControllerBase
{
    private readonly ReservationRepository repository;

    public FlightsController(ReservationRepository repository)
    {
        this.repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FlightDto>>> GetFlights()
    {
        return Ok(await repository.GetFlightsAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FlightDto>> GetFlight(int id)
    {
        var flight = await repository.GetFlightAsync(id);
        return flight is null ? NotFound() : Ok(flight);
    }

    [HttpPost]
    public async Task<ActionResult<FlightDto>> CreateFlight(CreateFlightRequest request)
    {
        var flight = new Flight
        {
            FlightNumber = request.FlightNumber,
            Origin = request.Origin,
            Destination = request.Destination,
            DepartureTime = request.DepartureTime,
            ArrivalTime = request.ArrivalTime,
            TotalSeats = request.TotalSeats,
            AvailableSeats = request.TotalSeats,
            Price = request.Price,
            Status = request.Status
        };

        var created = await repository.CreateFlightAsync(flight);
        return CreatedAtAction(nameof(GetFlight), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<FlightDto>> UpdateFlight(int id, UpdateFlightRequest request)
    {
        var flight = new Flight
        {
            FlightNumber = request.FlightNumber,
            Origin = request.Origin,
            Destination = request.Destination,
            DepartureTime = request.DepartureTime,
            ArrivalTime = request.ArrivalTime,
            TotalSeats = request.TotalSeats,
            Price = request.Price,
            Status = request.Status
        };

        try
        {
            var updated = await repository.UpdateFlightAsync(id, flight);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteFlight(int id)
    {
        try
        {
            var deleted = await repository.DeleteFlightAsync(id);
            return deleted ? NoContent() : NotFound();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }
}
