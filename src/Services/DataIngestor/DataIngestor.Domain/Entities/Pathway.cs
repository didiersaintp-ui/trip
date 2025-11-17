using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a pathway connecting locations within a station (for accessibility)
/// GTFS: pathways.txt
/// </summary>
public sealed class Pathway : BaseEntity
{
    /// <summary>
    /// Network this pathway belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS pathway_id
    /// </summary>
    public string PathwayId { get; private set; }

    /// <summary>
    /// From location ID
    /// </summary>
    public Guid FromStopId { get; private set; }

    /// <summary>
    /// GTFS from_stop_id
    /// </summary>
    public string GtfsFromStopId { get; private set; }

    /// <summary>
    /// To location ID
    /// </summary>
    public Guid ToStopId { get; private set; }

    /// <summary>
    /// GTFS to_stop_id
    /// </summary>
    public string GtfsToStopId { get; private set; }

    /// <summary>
    /// Pathway mode:
    /// 1 = walkway, 2 = stairs, 3 = moving sidewalk/travelator,
    /// 4 = escalator, 5 = elevator, 6 = fare gate, 7 = exit gate
    /// </summary>
    public int PathwayMode { get; private set; }

    /// <summary>
    /// Is bidirectional: 0 = unidirectional, 1 = bidirectional
    /// </summary>
    public bool IsBidirectional { get; private set; }

    /// <summary>
    /// Length of pathway in meters
    /// </summary>
    public double? Length { get; private set; }

    /// <summary>
    /// Traversal time in seconds
    /// </summary>
    public int? TraversalTime { get; private set; }

    /// <summary>
    /// Number of stairs (positive for up, negative for down)
    /// </summary>
    public int? StairCount { get; private set; }

    /// <summary>
    /// Maximum slope of pathway
    /// </summary>
    public double? MaxSlope { get; private set; }

    /// <summary>
    /// Minimum width of pathway in meters
    /// </summary>
    public double? MinWidth { get; private set; }

    /// <summary>
    /// Signposted as accessible (for wheelchairs)
    /// </summary>
    public string? SignpostedAs { get; private set; }

    /// <summary>
    /// Reversed signposted text (for bidirectional pathways)
    /// </summary>
    public string? ReversedSignpostedAs { get; private set; }

    private Pathway() : base()
    {
        PathwayId = string.Empty;
        GtfsFromStopId = string.Empty;
        GtfsToStopId = string.Empty;
    }

    private Pathway(
        Guid networkId,
        string pathwayId,
        Guid fromStopId,
        string gtfsFromStopId,
        Guid toStopId,
        string gtfsToStopId,
        int pathwayMode,
        bool isBidirectional,
        double? length = null,
        int? traversalTime = null,
        int? stairCount = null,
        double? maxSlope = null,
        double? minWidth = null,
        string? signpostedAs = null,
        string? reversedSignpostedAs = null) : base()
    {
        NetworkId = networkId;
        PathwayId = pathwayId;
        FromStopId = fromStopId;
        GtfsFromStopId = gtfsFromStopId;
        ToStopId = toStopId;
        GtfsToStopId = gtfsToStopId;
        PathwayMode = pathwayMode;
        IsBidirectional = isBidirectional;
        Length = length;
        TraversalTime = traversalTime;
        StairCount = stairCount;
        MaxSlope = maxSlope;
        MinWidth = minWidth;
        SignpostedAs = signpostedAs;
        ReversedSignpostedAs = reversedSignpostedAs;
    }

    /// <summary>
    /// Creates a new pathway
    /// </summary>
    public static Pathway Create(
        Guid networkId,
        string pathwayId,
        Guid fromStopId,
        string gtfsFromStopId,
        Guid toStopId,
        string gtfsToStopId,
        int pathwayMode,
        bool isBidirectional,
        double? length = null,
        int? traversalTime = null,
        int? stairCount = null,
        double? maxSlope = null,
        double? minWidth = null,
        string? signpostedAs = null,
        string? reversedSignpostedAs = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(pathwayId))
            throw new ArgumentException("Pathway ID is required", nameof(pathwayId));

        if (fromStopId == Guid.Empty)
            throw new ArgumentException("From stop ID is required", nameof(fromStopId));

        if (toStopId == Guid.Empty)
            throw new ArgumentException("To stop ID is required", nameof(toStopId));

        if (pathwayMode < 1 || pathwayMode > 7)
            throw new ArgumentException("Pathway mode must be between 1 and 7", nameof(pathwayMode));

        return new Pathway(networkId, pathwayId, fromStopId, gtfsFromStopId, toStopId, gtfsToStopId,
            pathwayMode, isBidirectional, length, traversalTime, stairCount, maxSlope, minWidth,
            signpostedAs, reversedSignpostedAs);
    }

    /// <summary>
    /// True if pathway is wheelchair accessible
    /// </summary>
    public bool IsWheelchairAccessible => PathwayMode == 1 || PathwayMode == 3 || PathwayMode == 5;
}
