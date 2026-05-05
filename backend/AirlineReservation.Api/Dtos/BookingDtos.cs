namespace AirlineReservation.Api.Dtos;

public sealed record BookingDto(
    int Id,
    string BookingReference,
    int FlightId,
    string FlightNumber,
    string PassengerName,
    string PassengerEmail,
    int SeatCount,
    DateTime CreatedAt,
    string Status);

public sealed record CreateBookingRequest(
    int FlightId,
    string PassengerName,
    string PassengerEmail,
    int SeatCount);

public sealed record UpdateBookingRequest(
    int FlightId,
    string PassengerName,
    string PassengerEmail,
    int SeatCount,
    string Status);
