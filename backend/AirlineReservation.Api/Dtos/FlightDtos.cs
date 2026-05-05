namespace AirlineReservation.Api.Dtos;

public sealed record FlightDto(
    int Id,
    string FlightNumber,
    string Origin,
    string Destination,
    DateTime DepartureTime,
    DateTime ArrivalTime,
    int TotalSeats,
    int AvailableSeats,
    decimal Price,
    string Status);

public sealed record CreateFlightRequest(
    string FlightNumber,
    string Origin,
    string Destination,
    DateTime DepartureTime,
    DateTime ArrivalTime,
    int TotalSeats,
    decimal Price,
    string Status);

public sealed record UpdateFlightRequest(
    string FlightNumber,
    string Origin,
    string Destination,
    DateTime DepartureTime,
    DateTime ArrivalTime,
    int TotalSeats,
    decimal Price,
    string Status);
