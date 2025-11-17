namespace BookingService.Infrastructure.Services.TransportApiClients;

/// <summary>
/// Interface for SNCF Connect API integration
/// Requires partnership agreement with SNCF
/// </summary>
public interface ISncfConnectClient
{
    /// <summary>
    /// Check seat availability for a train journey
    /// </summary>
    Task<SeatAvailabilityResponse> CheckSeatAvailabilityAsync(
        string trainNumber,
        DateTime departureDate,
        int passengerCount,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Create a reservation in SNCF system
    /// </summary>
    Task<SncfReservationResponse> CreateReservationAsync(
        SncfReservationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancel a reservation in SNCF system
    /// </summary>
    Task<bool> CancelReservationAsync(
        string sncfReservationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieve reservation details from SNCF
    /// </summary>
    Task<SncfReservationDetails> GetReservationDetailsAsync(
        string sncfReservationId,
        CancellationToken cancellationToken = default);
}

public class SeatAvailabilityResponse
{
    public bool IsAvailable { get; set; }
    public int AvailableSeats { get; set; }
    public List<string> AvailableClasses { get; set; } = new();
}

public class SncfReservationRequest
{
    public string TrainNumber { get; set; } = string.Empty;
    public DateTime DepartureDate { get; set; }
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public List<PassengerInfo> Passengers { get; set; } = new();
    public string Class { get; set; } = "2"; // 1st or 2nd class
}

public class PassengerInfo
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string PassengerType { get; set; } = "Adult";
}

public class SncfReservationResponse
{
    public string SncfReservationId { get; set; } = string.Empty;
    public string Pnr { get; set; } = string.Empty; // Passenger Name Record
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}

public class SncfReservationDetails
{
    public string ReservationId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<SeatAssignment> SeatAssignments { get; set; } = new();
}

public class SeatAssignment
{
    public string PassengerName { get; set; } = string.Empty;
    public string Coach { get; set; } = string.Empty;
    public string SeatNumber { get; set; } = string.Empty;
}
