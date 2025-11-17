namespace DataIngestor.Domain.Enums;

/// <summary>
/// GTFS route types as defined in the GTFS specification
/// https://developers.google.com/transit/gtfs/reference#routestxt
/// </summary>
public enum RouteType
{
    /// <summary>
    /// Tram, Streetcar, Light rail
    /// </summary>
    Tram = 0,

    /// <summary>
    /// Subway, Metro
    /// </summary>
    Subway = 1,

    /// <summary>
    /// Rail (intercity or long-distance)
    /// </summary>
    Rail = 2,

    /// <summary>
    /// Bus
    /// </summary>
    Bus = 3,

    /// <summary>
    /// Ferry
    /// </summary>
    Ferry = 4,

    /// <summary>
    /// Cable tram
    /// </summary>
    CableTram = 5,

    /// <summary>
    /// Aerial lift, suspended cable car (gondola, aerial tramway)
    /// </summary>
    AerialLift = 6,

    /// <summary>
    /// Funicular (rail system on steep incline)
    /// </summary>
    Funicular = 7,

    /// <summary>
    /// Trolleybus
    /// </summary>
    Trolleybus = 11,

    /// <summary>
    /// Monorail
    /// </summary>
    Monorail = 12
}
