using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a public transportation network (aggregate root)
/// </summary>
public sealed class Network : AggregateRoot
{
    private readonly List<Agency> _agencies = new();
    private readonly List<Route> _routes = new();
    private readonly List<Stop> _stops = new();
    private readonly List<Trip> _trips = new();

    /// <summary>
    /// Network name
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Network code (e.g., RATP, SNCF)
    /// </summary>
    public string Code { get; private set; }

    /// <summary>
    /// GTFS feed that provides this network's data
    /// </summary>
    public Guid GtfsFeedId { get; private set; }

    /// <summary>
    /// Timezone of the network (e.g., Europe/Paris)
    /// </summary>
    public string Timezone { get; private set; }

    /// <summary>
    /// ISO 639-1 language code
    /// </summary>
    public string? LanguageCode { get; private set; }

    /// <summary>
    /// Phone number for customer service
    /// </summary>
    public string? PhoneNumber { get; private set; }

    /// <summary>
    /// URL for the network's website
    /// </summary>
    public string? WebsiteUrl { get; private set; }

    /// <summary>
    /// Start date of service validity
    /// </summary>
    public DateOnly? ValidFrom { get; private set; }

    /// <summary>
    /// End date of service validity
    /// </summary>
    public DateOnly? ValidUntil { get; private set; }

    /// <summary>
    /// Agencies operating in this network
    /// </summary>
    public IReadOnlyCollection<Agency> Agencies => _agencies.AsReadOnly();

    /// <summary>
    /// Routes in this network
    /// </summary>
    public IReadOnlyCollection<Route> Routes => _routes.AsReadOnly();

    /// <summary>
    /// Stops in this network
    /// </summary>
    public IReadOnlyCollection<Stop> Stops => _stops.AsReadOnly();

    /// <summary>
    /// Trips in this network
    /// </summary>
    public IReadOnlyCollection<Trip> Trips => _trips.AsReadOnly();

    private Network() : base()
    {
        Name = string.Empty;
        Code = string.Empty;
        Timezone = string.Empty;
    }

    private Network(
        Guid gtfsFeedId,
        string name,
        string code,
        string timezone,
        string? languageCode = null,
        string? phoneNumber = null,
        string? websiteUrl = null) : base()
    {
        GtfsFeedId = gtfsFeedId;
        Name = name;
        Code = code;
        Timezone = timezone;
        LanguageCode = languageCode;
        PhoneNumber = phoneNumber;
        WebsiteUrl = websiteUrl;
    }

    /// <summary>
    /// Creates a new network
    /// </summary>
    public static Network Create(
        Guid gtfsFeedId,
        string name,
        string code,
        string timezone,
        string? languageCode = null,
        string? phoneNumber = null,
        string? websiteUrl = null)
    {
        if (gtfsFeedId == Guid.Empty)
            throw new ArgumentException("GTFS feed ID is required", nameof(gtfsFeedId));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Network name is required", nameof(name));

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Network code is required", nameof(code));

        if (string.IsNullOrWhiteSpace(timezone))
            throw new ArgumentException("Timezone is required", nameof(timezone));

        return new Network(gtfsFeedId, name, code, timezone, languageCode, phoneNumber, websiteUrl);
    }

    /// <summary>
    /// Updates network information
    /// </summary>
    public void Update(
        string? name = null,
        string? timezone = null,
        string? languageCode = null,
        string? phoneNumber = null,
        string? websiteUrl = null,
        DateOnly? validFrom = null,
        DateOnly? validUntil = null)
    {
        if (!string.IsNullOrWhiteSpace(name))
            Name = name;

        if (!string.IsNullOrWhiteSpace(timezone))
            Timezone = timezone;

        LanguageCode = languageCode;
        PhoneNumber = phoneNumber;
        WebsiteUrl = websiteUrl;
        ValidFrom = validFrom;
        ValidUntil = validUntil;

        MarkAsModified();
    }

    /// <summary>
    /// Adds an agency to the network
    /// </summary>
    public void AddAgency(Agency agency)
    {
        if (!_agencies.Contains(agency))
        {
            _agencies.Add(agency);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a route to the network
    /// </summary>
    public void AddRoute(Route route)
    {
        if (!_routes.Contains(route))
        {
            _routes.Add(route);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a stop to the network
    /// </summary>
    public void AddStop(Stop stop)
    {
        if (!_stops.Contains(stop))
        {
            _stops.Add(stop);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a trip to the network
    /// </summary>
    public void AddTrip(Trip trip)
    {
        if (!_trips.Contains(trip))
        {
            _trips.Add(trip);
            MarkAsModified();
        }
    }
}
