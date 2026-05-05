namespace AirlineReservation.Api.Models;

public sealed class Booking
{
    public int Id { get; set; }

    public string BookingReference { get; set; } = string.Empty;

    public int FlightId { get; set; }

    public string PassengerName { get; set; } = string.Empty;

    public string PassengerEmail { get; set; } = string.Empty;

    public int SeatCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public string Status { get; set; } = BookingStatus.Confirmed;
}
