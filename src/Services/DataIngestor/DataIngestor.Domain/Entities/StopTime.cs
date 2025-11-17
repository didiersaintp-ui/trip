using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a scheduled stop time for a trip
/// </summary>
public sealed class StopTime : BaseEntity
{
    /// <summary>
    /// Trip this stop time belongs to
    /// </summary>
    public Guid TripId { get; private set; }

    /// <summary>
    /// Stop where this stop time occurs
    /// </summary>
    public Guid StopId { get; private set; }

    /// <summary>
    /// Arrival time at the stop (seconds since midnight)
    /// </summary>
    public int ArrivalTime { get; private set; }

    /// <summary>
    /// Departure time from the stop (seconds since midnight)
    /// </summary>
    public int DepartureTime { get; private set; }

    /// <summary>
    /// Sequence number of the stop in the trip
    /// </summary>
    public int StopSequence { get; private set; }

    /// <summary>
    /// Text that appears on signage identifying the trip's destination
    /// </summary>
    public string? Headsign { get; private set; }

    /// <summary>
    /// Pickup type (0 = regular, 1 = none, 2 = phone, 3 = driver)
    /// </summary>
    public int PickupType { get; private set; }

    /// <summary>
    /// Drop off type (0 = regular, 1 = none, 2 = phone, 3 = driver)
    /// </summary>
    public int DropOffType { get; private set; }

    /// <summary>
    /// Indicates if rider can board without alighting passengers
    /// </summary>
    public bool ContinuousPickup { get; private set; }

    /// <summary>
    /// Indicates if rider can alight at any point
    /// </summary>
    public bool ContinuousDropOff { get; private set; }

    /// <summary>
    /// Actual distance traveled from the first stop (in meters)
    /// </summary>
    public double? ShapeDistTraveled { get; private set; }

    /// <summary>
    /// Whether this is a timepoint (exact times vs approximate)
    /// </summary>
    public bool Timepoint { get; private set; }

    private StopTime() : base()
    {
    }

    private StopTime(
        Guid tripId,
        Guid stopId,
        int arrivalTime,
        int departureTime,
        int stopSequence,
        string? headsign = null,
        int pickupType = 0,
        int dropOffType = 0,
        bool continuousPickup = false,
        bool continuousDropOff = false,
        double? shapeDistTraveled = null,
        bool timepoint = true) : base()
    {
        TripId = tripId;
        StopId = stopId;
        ArrivalTime = arrivalTime;
        DepartureTime = departureTime;
        StopSequence = stopSequence;
        Headsign = headsign;
        PickupType = pickupType;
        DropOffType = dropOffType;
        ContinuousPickup = continuousPickup;
        ContinuousDropOff = continuousDropOff;
        ShapeDistTraveled = shapeDistTraveled;
        Timepoint = timepoint;
    }

    /// <summary>
    /// Creates a new stop time
    /// </summary>
    public static StopTime Create(
        Guid tripId,
        Guid stopId,
        int arrivalTime,
        int departureTime,
        int stopSequence,
        string? headsign = null,
        int pickupType = 0,
        int dropOffType = 0,
        bool continuousPickup = false,
        bool continuousDropOff = false,
        double? shapeDistTraveled = null,
        bool timepoint = true)
    {
        if (tripId == Guid.Empty)
            throw new ArgumentException("Trip ID is required", nameof(tripId));

        if (stopId == Guid.Empty)
            throw new ArgumentException("Stop ID is required", nameof(stopId));

        if (arrivalTime < 0)
            throw new ArgumentException("Arrival time cannot be negative", nameof(arrivalTime));

        if (departureTime < 0)
            throw new ArgumentException("Departure time cannot be negative", nameof(departureTime));

        if (stopSequence < 0)
            throw new ArgumentException("Stop sequence cannot be negative", nameof(stopSequence));

        return new StopTime(tripId, stopId, arrivalTime, departureTime, stopSequence,
            headsign, pickupType, dropOffType, continuousPickup, continuousDropOff,
            shapeDistTraveled, timepoint);
    }

    /// <summary>
    /// Updates stop time information
    /// </summary>
    public void Update(
        int? arrivalTime = null,
        int? departureTime = null,
        string? headsign = null,
        int? pickupType = null,
        int? dropOffType = null,
        bool? continuousPickup = null,
        bool? continuousDropOff = null,
        double? shapeDistTraveled = null,
        bool? timepoint = null)
    {
        if (arrivalTime.HasValue)
        {
            if (arrivalTime.Value < 0)
                throw new ArgumentException("Arrival time cannot be negative", nameof(arrivalTime));
            ArrivalTime = arrivalTime.Value;
        }

        if (departureTime.HasValue)
        {
            if (departureTime.Value < 0)
                throw new ArgumentException("Departure time cannot be negative", nameof(departureTime));
            DepartureTime = departureTime.Value;
        }

        Headsign = headsign;

        if (pickupType.HasValue)
            PickupType = pickupType.Value;

        if (dropOffType.HasValue)
            DropOffType = dropOffType.Value;

        if (continuousPickup.HasValue)
            ContinuousPickup = continuousPickup.Value;

        if (continuousDropOff.HasValue)
            ContinuousDropOff = continuousDropOff.Value;

        ShapeDistTraveled = shapeDistTraveled;

        if (timepoint.HasValue)
            Timepoint = timepoint.Value;

        MarkAsModified();
    }

    /// <summary>
    /// Converts arrival time from seconds to TimeSpan
    /// </summary>
    public TimeSpan GetArrivalTimeSpan()
    {
        return TimeSpan.FromSeconds(ArrivalTime);
    }

    /// <summary>
    /// Converts departure time from seconds to TimeSpan
    /// </summary>
    public TimeSpan GetDepartureTimeSpan()
    {
        return TimeSpan.FromSeconds(DepartureTime);
    }
}
