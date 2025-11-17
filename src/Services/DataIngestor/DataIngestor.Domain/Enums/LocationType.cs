namespace DataIngestor.Domain.Enums;

/// <summary>
/// Type of location in GTFS stop hierarchy
/// </summary>
public enum LocationType
{
    /// <summary>
    /// Stop or platform (default)
    /// </summary>
    StopOrPlatform = 0,

    /// <summary>
    /// Station (contains stops/platforms)
    /// </summary>
    Station = 1,

    /// <summary>
    /// Entrance/Exit to a station
    /// </summary>
    EntranceExit = 2,

    /// <summary>
    /// Generic node within a station
    /// </summary>
    GenericNode = 3,

    /// <summary>
    /// Boarding area
    /// </summary>
    BoardingArea = 4
}
