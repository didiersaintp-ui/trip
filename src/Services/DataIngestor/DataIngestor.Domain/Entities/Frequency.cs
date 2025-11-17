using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a frequency-based service (headway-based trips)
/// GTFS: frequencies.txt
/// </summary>
public sealed class Frequency : BaseEntity
{
    /// <summary>
    /// Network this frequency belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// Trip ID
    /// </summary>
    public Guid TripId { get; private set; }

    /// <summary>
    /// GTFS trip_id
    /// </summary>
    public string GtfsTripId { get; private set; }

    /// <summary>
    /// Time when service begins (seconds since midnight)
    /// </summary>
    public int StartTime { get; private set; }

    /// <summary>
    /// Time when service ends (seconds since midnight)
    /// </summary>
    public int EndTime { get; private set; }

    /// <summary>
    /// Time between departures (headway in seconds)
    /// </summary>
    public int Headway { get; private set; }

    /// <summary>
    /// Exact times: 0 = frequency-based, 1 = schedule-based
    /// </summary>
    public int? ExactTimes { get; private set; }

    private Frequency() : base()
    {
        GtfsTripId = string.Empty;
    }

    private Frequency(
        Guid networkId,
        Guid tripId,
        string gtfsTripId,
        int startTime,
        int endTime,
        int headway,
        int? exactTimes = null) : base()
    {
        NetworkId = networkId;
        TripId = tripId;
        GtfsTripId = gtfsTripId;
        StartTime = startTime;
        EndTime = endTime;
        Headway = headway;
        ExactTimes = exactTimes;
    }

    /// <summary>
    /// Creates a new frequency entry
    /// </summary>
    public static Frequency Create(
        Guid networkId,
        Guid tripId,
        string gtfsTripId,
        int startTime,
        int endTime,
        int headway,
        int? exactTimes = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (tripId == Guid.Empty)
            throw new ArgumentException("Trip ID is required", nameof(tripId));

        if (string.IsNullOrWhiteSpace(gtfsTripId))
            throw new ArgumentException("GTFS Trip ID is required", nameof(gtfsTripId));

        if (startTime < 0)
            throw new ArgumentException("Start time must be non-negative", nameof(startTime));

        if (endTime <= startTime)
            throw new ArgumentException("End time must be after start time", nameof(endTime));

        if (headway <= 0)
            throw new ArgumentException("Headway must be positive", nameof(headway));

        return new Frequency(networkId, tripId, gtfsTripId, startTime, endTime, headway, exactTimes);
    }

    /// <summary>
    /// Checks if frequency is active at a specific time
    /// </summary>
    public bool IsActiveAt(int secondsSinceMidnight)
    {
        return secondsSinceMidnight >= StartTime && secondsSinceMidnight <= EndTime;
    }
}
