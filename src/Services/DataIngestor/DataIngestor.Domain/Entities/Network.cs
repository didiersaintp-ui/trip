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
    private readonly List<Calendar> _calendars = new();
    private readonly List<CalendarDate> _calendarDates = new();
    private readonly List<Shape> _shapes = new();
    private readonly List<Frequency> _frequencies = new();
    private readonly List<Transfer> _transfers = new();
    private readonly List<Pathway> _pathways = new();
    private readonly List<Level> _levels = new();
    private readonly List<FareAttribute> _fareAttributes = new();
    private readonly List<FareRule> _fareRules = new();
    private readonly List<Translation> _translations = new();
    private readonly List<Attribution> _attributions = new();
    private FeedInfo? _feedInfo;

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

    /// <summary>
    /// Service calendars in this network
    /// </summary>
    public IReadOnlyCollection<Calendar> Calendars => _calendars.AsReadOnly();

    /// <summary>
    /// Calendar date exceptions in this network
    /// </summary>
    public IReadOnlyCollection<CalendarDate> CalendarDates => _calendarDates.AsReadOnly();

    /// <summary>
    /// Shape points in this network
    /// </summary>
    public IReadOnlyCollection<Shape> Shapes => _shapes.AsReadOnly();

    /// <summary>
    /// Frequency-based services in this network
    /// </summary>
    public IReadOnlyCollection<Frequency> Frequencies => _frequencies.AsReadOnly();

    /// <summary>
    /// Transfer rules in this network
    /// </summary>
    public IReadOnlyCollection<Transfer> Transfers => _transfers.AsReadOnly();

    /// <summary>
    /// Pathways in this network (for accessibility)
    /// </summary>
    public IReadOnlyCollection<Pathway> Pathways => _pathways.AsReadOnly();

    /// <summary>
    /// Levels in this network (for accessibility)
    /// </summary>
    public IReadOnlyCollection<Level> Levels => _levels.AsReadOnly();

    /// <summary>
    /// Fare attributes in this network
    /// </summary>
    public IReadOnlyCollection<FareAttribute> FareAttributes => _fareAttributes.AsReadOnly();

    /// <summary>
    /// Fare rules in this network
    /// </summary>
    public IReadOnlyCollection<FareRule> FareRules => _fareRules.AsReadOnly();

    /// <summary>
    /// Translations in this network
    /// </summary>
    public IReadOnlyCollection<Translation> Translations => _translations.AsReadOnly();

    /// <summary>
    /// Attributions in this network
    /// </summary>
    public IReadOnlyCollection<Attribution> Attributions => _attributions.AsReadOnly();

    /// <summary>
    /// Feed information metadata
    /// </summary>
    public FeedInfo? FeedInfo => _feedInfo;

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

    /// <summary>
    /// Adds a calendar to the network
    /// </summary>
    public void AddCalendar(Calendar calendar)
    {
        if (!_calendars.Contains(calendar))
        {
            _calendars.Add(calendar);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a calendar date exception to the network
    /// </summary>
    public void AddCalendarDate(CalendarDate calendarDate)
    {
        if (!_calendarDates.Contains(calendarDate))
        {
            _calendarDates.Add(calendarDate);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a shape point to the network
    /// </summary>
    public void AddShape(Shape shape)
    {
        if (!_shapes.Contains(shape))
        {
            _shapes.Add(shape);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a frequency to the network
    /// </summary>
    public void AddFrequency(Frequency frequency)
    {
        if (!_frequencies.Contains(frequency))
        {
            _frequencies.Add(frequency);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a transfer to the network
    /// </summary>
    public void AddTransfer(Transfer transfer)
    {
        if (!_transfers.Contains(transfer))
        {
            _transfers.Add(transfer);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a pathway to the network
    /// </summary>
    public void AddPathway(Pathway pathway)
    {
        if (!_pathways.Contains(pathway))
        {
            _pathways.Add(pathway);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a level to the network
    /// </summary>
    public void AddLevel(Level level)
    {
        if (!_levels.Contains(level))
        {
            _levels.Add(level);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a fare attribute to the network
    /// </summary>
    public void AddFareAttribute(FareAttribute fareAttribute)
    {
        if (!_fareAttributes.Contains(fareAttribute))
        {
            _fareAttributes.Add(fareAttribute);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a fare rule to the network
    /// </summary>
    public void AddFareRule(FareRule fareRule)
    {
        if (!_fareRules.Contains(fareRule))
        {
            _fareRules.Add(fareRule);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds a translation to the network
    /// </summary>
    public void AddTranslation(Translation translation)
    {
        if (!_translations.Contains(translation))
        {
            _translations.Add(translation);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Adds an attribution to the network
    /// </summary>
    public void AddAttribution(Attribution attribution)
    {
        if (!_attributions.Contains(attribution))
        {
            _attributions.Add(attribution);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Sets feed information metadata
    /// </summary>
    public void SetFeedInfo(FeedInfo feedInfo)
    {
        _feedInfo = feedInfo;
        MarkAsModified();
    }
}
