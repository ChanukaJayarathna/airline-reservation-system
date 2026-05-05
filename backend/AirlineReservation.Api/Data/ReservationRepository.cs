using AirlineReservation.Api.Dtos;
using AirlineReservation.Api.Models;
using MySqlConnector;

namespace AirlineReservation.Api.Data;

public sealed class ReservationRepository
{
    private readonly IConfiguration configuration;

    public ReservationRepository(IConfiguration configuration)
    {
        this.configuration = configuration;
    }

    private string ConnectionString =>
        configuration.GetConnectionString("AirlineReservation")
        ?? throw new InvalidOperationException("Missing AirlineReservation connection string.");

    public async Task InitializeAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS flights (
                id INT AUTO_INCREMENT PRIMARY KEY,
                flight_number VARCHAR(32) NOT NULL UNIQUE,
                origin VARCHAR(80) NOT NULL,
                destination VARCHAR(80) NOT NULL,
                departure_time DATETIME NOT NULL,
                arrival_time DATETIME NOT NULL,
                total_seats INT NOT NULL,
                available_seats INT NOT NULL,
                price DECIMAL(10,2) NOT NULL,
                status VARCHAR(20) NOT NULL
            );
            """);

        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS bookings (
                id INT AUTO_INCREMENT PRIMARY KEY,
                booking_reference VARCHAR(16) NOT NULL UNIQUE,
                flight_id INT NOT NULL,
                passenger_name VARCHAR(120) NOT NULL,
                passenger_email VARCHAR(120) NOT NULL,
                seat_count INT NOT NULL,
                created_at DATETIME NOT NULL,
                status VARCHAR(20) NOT NULL,
                CONSTRAINT fk_bookings_flights FOREIGN KEY (flight_id) REFERENCES flights(id) ON DELETE RESTRICT
            );
            """);
    }

    public async Task SeedFlightsAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string countSql = "SELECT COUNT(*) FROM flights;";
        var count = await ExecuteScalarAsync<long>(connection, countSql);
        if (count > 0)
        {
            return;
        }

        var sampleFlights = new[]
        {
            new Flight
            {
                FlightNumber = "AR101",
                Origin = "New York",
                Destination = "London",
                DepartureTime = DateTime.UtcNow.AddDays(1).Date.AddHours(9),
                ArrivalTime = DateTime.UtcNow.AddDays(1).Date.AddHours(17),
                TotalSeats = 180,
                AvailableSeats = 180,
                Price = 799.00m,
                Status = FlightStatus.Scheduled
            },
            new Flight
            {
                FlightNumber = "AR202",
                Origin = "Dubai",
                Destination = "Singapore",
                DepartureTime = DateTime.UtcNow.AddDays(2).Date.AddHours(14),
                ArrivalTime = DateTime.UtcNow.AddDays(2).Date.AddHours(22),
                TotalSeats = 210,
                AvailableSeats = 210,
                Price = 649.00m,
                Status = FlightStatus.Scheduled
            },
            new Flight
            {
                FlightNumber = "AR303",
                Origin = "Paris",
                Destination = "Tokyo",
                DepartureTime = DateTime.UtcNow.AddDays(3).Date.AddHours(11),
                ArrivalTime = DateTime.UtcNow.AddDays(3).Date.AddHours(23),
                TotalSeats = 220,
                AvailableSeats = 220,
                Price = 1099.00m,
                Status = FlightStatus.Scheduled
            }
        };

        foreach (var flight in sampleFlights)
        {
            await CreateFlightAsync(flight);
        }
    }

    public async Task<IReadOnlyList<FlightDto>> GetFlightsAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT id, flight_number, origin, destination, departure_time, arrival_time, total_seats, available_seats, price, status
            FROM flights
            ORDER BY departure_time;
            """;

        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var flights = new List<FlightDto>();

        while (await reader.ReadAsync())
        {
            flights.Add(MapFlight(reader));
        }

        return flights;
    }

    public async Task<FlightDto?> GetFlightAsync(int id)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT id, flight_number, origin, destination, departure_time, arrival_time, total_seats, available_seats, price, status
            FROM flights
            WHERE id = @Id;
            """;

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", id);
        await using var reader = await command.ExecuteReaderAsync();

        return await reader.ReadAsync() ? MapFlight(reader) : null;
    }

    public async Task<FlightDto> CreateFlightAsync(Flight flight)
    {
        flight.AvailableSeats = flight.TotalSeats;

        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            INSERT INTO flights (flight_number, origin, destination, departure_time, arrival_time, total_seats, available_seats, price, status)
            VALUES (@FlightNumber, @Origin, @Destination, @DepartureTime, @ArrivalTime, @TotalSeats, @AvailableSeats, @Price, @Status);
            """;

        await using var command = new MySqlCommand(sql, connection);
        AddFlightParameters(command, flight);
        await command.ExecuteNonQueryAsync();
        flight.Id = (int)command.LastInsertedId;

        return new FlightDto(
            flight.Id,
            flight.FlightNumber,
            flight.Origin,
            flight.Destination,
            flight.DepartureTime,
            flight.ArrivalTime,
            flight.TotalSeats,
            flight.AvailableSeats,
            flight.Price,
            flight.Status);
    }

    public async Task<FlightDto?> UpdateFlightAsync(int id, Flight flight)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var existing = await GetFlightCapacityAsync(connection, transaction, id);
        if (existing is null)
        {
            await transaction.RollbackAsync();
            return null;
        }

        var bookedSeats = existing.TotalSeats - existing.AvailableSeats;
        if (flight.TotalSeats < bookedSeats)
        {
            throw new InvalidOperationException("Cannot reduce total seats below the number of already booked seats.");
        }

        var availableSeats = flight.TotalSeats - bookedSeats;
        const string sql = """
            UPDATE flights
            SET flight_number = @FlightNumber,
                origin = @Origin,
                destination = @Destination,
                departure_time = @DepartureTime,
                arrival_time = @ArrivalTime,
                total_seats = @TotalSeats,
                available_seats = @AvailableSeats,
                price = @Price,
                status = @Status
            WHERE id = @Id;
            """;

        await using (var command = new MySqlCommand(sql, connection, transaction))
        {
            command.Parameters.AddWithValue("@Id", id);
            AddFlightParameters(command, flight, availableSeats);
            await command.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return await GetFlightAsync(id);
    }

    public async Task<bool> DeleteFlightAsync(int id)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string bookingCountSql = "SELECT COUNT(*) FROM bookings WHERE flight_id = @Id;";
        await using (var bookingCountCommand = new MySqlCommand(bookingCountSql, connection))
        {
            bookingCountCommand.Parameters.AddWithValue("@Id", id);
            var bookingCount = Convert.ToInt64(await bookingCountCommand.ExecuteScalarAsync());
            if (bookingCount > 0)
            {
                throw new InvalidOperationException("Cannot delete a flight that already has bookings.");
            }
        }

        const string deleteSql = "DELETE FROM flights WHERE id = @Id;";
        await using var deleteCommand = new MySqlCommand(deleteSql, connection);
        deleteCommand.Parameters.AddWithValue("@Id", id);
        return await deleteCommand.ExecuteNonQueryAsync() > 0;
    }

    public async Task<IReadOnlyList<BookingDto>> GetBookingsAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT b.id, b.booking_reference, b.flight_id, f.flight_number, b.passenger_name, b.passenger_email, b.seat_count, b.created_at, b.status
            FROM bookings b
            INNER JOIN flights f ON f.id = b.flight_id
            ORDER BY b.created_at DESC;
            """;

        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var bookings = new List<BookingDto>();

        while (await reader.ReadAsync())
        {
            bookings.Add(MapBooking(reader));
        }

        return bookings;
    }

    public async Task<BookingDto?> GetBookingAsync(int id)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT b.id, b.booking_reference, b.flight_id, f.flight_number, b.passenger_name, b.passenger_email, b.seat_count, b.created_at, b.status
            FROM bookings b
            INNER JOIN flights f ON f.id = b.flight_id
            WHERE b.id = @Id;
            """;

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", id);
        await using var reader = await command.ExecuteReaderAsync();

        return await reader.ReadAsync() ? MapBooking(reader) : null;
    }

    public async Task<BookingDto> CreateBookingAsync(CreateBookingRequest request)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var flight = await GetFlightForBookingAsync(connection, transaction, request.FlightId);
        if (flight is null)
        {
            throw new KeyNotFoundException("Flight not found.");
        }

        ValidateSeatCount(request.SeatCount);
        if (flight.AvailableSeats < request.SeatCount)
        {
            throw new InvalidOperationException("Not enough seats available for the selected flight.");
        }

        await UpdateFlightAvailabilityAsync(connection, transaction, request.FlightId, -request.SeatCount);

        var booking = new Booking
        {
            BookingReference = GenerateBookingReference(),
            FlightId = request.FlightId,
            PassengerName = request.PassengerName.Trim(),
            PassengerEmail = request.PassengerEmail.Trim(),
            SeatCount = request.SeatCount,
            CreatedAt = DateTime.UtcNow,
            Status = BookingStatus.Confirmed
        };

        const string sql = """
            INSERT INTO bookings (booking_reference, flight_id, passenger_name, passenger_email, seat_count, created_at, status)
            VALUES (@BookingReference, @FlightId, @PassengerName, @PassengerEmail, @SeatCount, @CreatedAt, @Status);
            """;

        await using (var command = new MySqlCommand(sql, connection, transaction))
        {
            command.Parameters.AddWithValue("@BookingReference", booking.BookingReference);
            command.Parameters.AddWithValue("@FlightId", booking.FlightId);
            command.Parameters.AddWithValue("@PassengerName", booking.PassengerName);
            command.Parameters.AddWithValue("@PassengerEmail", booking.PassengerEmail);
            command.Parameters.AddWithValue("@SeatCount", booking.SeatCount);
            command.Parameters.AddWithValue("@CreatedAt", booking.CreatedAt);
            command.Parameters.AddWithValue("@Status", booking.Status);
            await command.ExecuteNonQueryAsync();
            booking.Id = (int)command.LastInsertedId;
        }

        await transaction.CommitAsync();
        return (await GetBookingAsync(booking.Id))!;
    }

    public async Task<BookingDto?> UpdateBookingAsync(int id, UpdateBookingRequest request)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var existing = await GetBookingForUpdateAsync(connection, transaction, id);
        if (existing is null)
        {
            await transaction.RollbackAsync();
            return null;
        }

        ValidateSeatCount(request.SeatCount);
        var status = string.IsNullOrWhiteSpace(request.Status) ? existing.Status : request.Status.Trim();

        if (existing.FlightId == request.FlightId)
        {
            var currentFlight = await GetFlightForBookingAsync(connection, transaction, request.FlightId)
                ?? throw new KeyNotFoundException("Flight not found.");

            var seatDifference = request.SeatCount - existing.SeatCount;
            if (seatDifference > currentFlight.AvailableSeats)
            {
                throw new InvalidOperationException("Not enough seats available for the selected flight.");
            }

            await UpdateFlightAvailabilityAsync(connection, transaction, request.FlightId, -seatDifference);
        }
        else
        {
            await UpdateFlightAvailabilityAsync(connection, transaction, existing.FlightId, existing.SeatCount);

            var nextFlight = await GetFlightForBookingAsync(connection, transaction, request.FlightId)
                ?? throw new KeyNotFoundException("Flight not found.");

            if (nextFlight.AvailableSeats < request.SeatCount)
            {
                throw new InvalidOperationException("Not enough seats available for the selected flight.");
            }

            await UpdateFlightAvailabilityAsync(connection, transaction, request.FlightId, -request.SeatCount);
        }

        const string sql = """
            UPDATE bookings
            SET flight_id = @FlightId,
                passenger_name = @PassengerName,
                passenger_email = @PassengerEmail,
                seat_count = @SeatCount,
                status = @Status
            WHERE id = @Id;
            """;

        await using (var command = new MySqlCommand(sql, connection, transaction))
        {
            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@FlightId", request.FlightId);
            command.Parameters.AddWithValue("@PassengerName", request.PassengerName.Trim());
            command.Parameters.AddWithValue("@PassengerEmail", request.PassengerEmail.Trim());
            command.Parameters.AddWithValue("@SeatCount", request.SeatCount);
            command.Parameters.AddWithValue("@Status", status);
            await command.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return await GetBookingAsync(id);
    }

    public async Task<bool> DeleteBookingAsync(int id)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var booking = await GetBookingSeatAsync(connection, transaction, id);
        if (booking is null)
        {
            await transaction.RollbackAsync();
            return false;
        }

        await UpdateFlightAvailabilityAsync(connection, transaction, booking.FlightId, booking.SeatCount);

        const string sql = "DELETE FROM bookings WHERE id = @Id;";
        await using (var command = new MySqlCommand(sql, connection, transaction))
        {
            command.Parameters.AddWithValue("@Id", id);
            await command.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return true;
    }

    private static void AddFlightParameters(MySqlCommand command, Flight flight, int? availableSeats = null)
    {
        command.Parameters.AddWithValue("@FlightNumber", flight.FlightNumber);
        command.Parameters.AddWithValue("@Origin", flight.Origin);
        command.Parameters.AddWithValue("@Destination", flight.Destination);
        command.Parameters.AddWithValue("@DepartureTime", flight.DepartureTime);
        command.Parameters.AddWithValue("@ArrivalTime", flight.ArrivalTime);
        command.Parameters.AddWithValue("@TotalSeats", flight.TotalSeats);
        command.Parameters.AddWithValue("@AvailableSeats", availableSeats ?? flight.AvailableSeats);
        command.Parameters.AddWithValue("@Price", flight.Price);
        command.Parameters.AddWithValue("@Status", flight.Status);
    }

    private static FlightDto MapFlight(MySqlDataReader reader) =>
        new(
            reader.GetInt32("id"),
            reader.GetString("flight_number"),
            reader.GetString("origin"),
            reader.GetString("destination"),
            reader.GetDateTime("departure_time"),
            reader.GetDateTime("arrival_time"),
            reader.GetInt32("total_seats"),
            reader.GetInt32("available_seats"),
            reader.GetDecimal("price"),
            reader.GetString("status"));

    private static BookingDto MapBooking(MySqlDataReader reader) =>
        new(
            reader.GetInt32("id"),
            reader.GetString("booking_reference"),
            reader.GetInt32("flight_id"),
            reader.GetString("flight_number"),
            reader.GetString("passenger_name"),
            reader.GetString("passenger_email"),
            reader.GetInt32("seat_count"),
            reader.GetDateTime("created_at"),
            reader.GetString("status"));

    private static string GenerateBookingReference() => $"AR-{Guid.NewGuid():N}"[..13].ToUpperInvariant();

    private static void ValidateSeatCount(int seatCount)
    {
        if (seatCount <= 0)
        {
            throw new InvalidOperationException("Seat count must be greater than zero.");
        }
    }

    private static async Task ExecuteAsync(MySqlConnection connection, string sql)
    {
        await using var command = new MySqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> ExecuteScalarAsync<T>(MySqlConnection connection, string sql)
    {
        await using var command = new MySqlCommand(sql, connection);
        var value = await command.ExecuteScalarAsync();
        return value is null ? 0 : Convert.ToInt64(value);
    }

    private static async Task<FlightCapacityRow?> GetFlightCapacityAsync(MySqlConnection connection, MySqlTransaction transaction, int id)
    {
        const string sql = """
            SELECT total_seats, available_seats
            FROM flights
            WHERE id = @Id
            FOR UPDATE;
            """;

        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@Id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new FlightCapacityRow(reader.GetInt32("total_seats"), reader.GetInt32("available_seats"))
            : null;
    }

    private static async Task<FlightCapacityRow?> GetFlightForBookingAsync(MySqlConnection connection, MySqlTransaction transaction, int id)
    {
        const string sql = """
            SELECT id, available_seats, total_seats
            FROM flights
            WHERE id = @Id
            FOR UPDATE;
            """;

        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@Id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new FlightCapacityRow(reader.GetInt32("total_seats"), reader.GetInt32("available_seats"))
            : null;
    }

    private static async Task UpdateFlightAvailabilityAsync(MySqlConnection connection, MySqlTransaction transaction, int flightId, int seatDelta)
    {
        const string sql = "UPDATE flights SET available_seats = available_seats + @SeatDelta WHERE id = @Id;";
        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@Id", flightId);
        command.Parameters.AddWithValue("@SeatDelta", seatDelta);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<BookingSeatRow?> GetBookingSeatAsync(MySqlConnection connection, MySqlTransaction transaction, int id)
    {
        const string sql = """
            SELECT flight_id, seat_count
            FROM bookings
            WHERE id = @Id
            FOR UPDATE;
            """;

        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@Id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new BookingSeatRow(reader.GetInt32("flight_id"), reader.GetInt32("seat_count"))
            : null;
    }

    private static async Task<BookingRow?> GetBookingForUpdateAsync(MySqlConnection connection, MySqlTransaction transaction, int id)
    {
        const string sql = """
            SELECT id, booking_reference, flight_id, passenger_name, passenger_email, seat_count, created_at, status
            FROM bookings
            WHERE id = @Id
            FOR UPDATE;
            """;

        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@Id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new BookingRow(
                reader.GetInt32("id"),
                reader.GetString("booking_reference"),
                reader.GetInt32("flight_id"),
                reader.GetString("passenger_name"),
                reader.GetString("passenger_email"),
                reader.GetInt32("seat_count"),
                reader.GetDateTime("created_at"),
                reader.GetString("status"))
            : null;
    }

    private sealed record FlightCapacityRow(int TotalSeats, int AvailableSeats);

    private sealed record BookingSeatRow(int FlightId, int SeatCount);

    private sealed record BookingRow(int Id, string BookingReference, int FlightId, string PassengerName, string PassengerEmail, int SeatCount, DateTime CreatedAt, string Status);
}
