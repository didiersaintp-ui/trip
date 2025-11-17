using CsvHelper;
using CsvHelper.Configuration;
using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Enums;
using DataIngestor.Domain.Services;
using DataIngestor.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.IO.Compression;

namespace DataIngestor.Infrastructure.Services;

/// <summary>
/// Implementation of IGtfsParserService
/// </summary>
public sealed class GtfsParserService : IGtfsParserService
{
    private readonly ILogger<GtfsParserService> _logger;

    public GtfsParserService(ILogger<GtfsParserService> logger)
    {
        _logger = logger;
    }

    public async Task<Network> ParseAsync(Guid feedId, string filePath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Parsing GTFS feed: {FilePath}", filePath);

        try
        {
            using var archive = ZipFile.OpenRead(filePath);

            // Read agency.txt (required)
            var agencyEntry = archive.GetEntry("agency.txt")
                ?? throw new InvalidOperationException("Missing required file: agency.txt");

            var agencies = await ReadCsvFileAsync<GtfsAgency>(agencyEntry, cancellationToken);
            if (!agencies.Any())
                throw new InvalidOperationException("No agencies found in agency.txt");

            // Create network from first agency
            var firstAgency = agencies.First();
            var network = Network.Create(
                feedId,
                firstAgency.AgencyName,
                firstAgency.AgencyId ?? "DEFAULT",
                firstAgency.AgencyTimezone,
                firstAgency.AgencyLang,
                firstAgency.AgencyPhone,
                firstAgency.AgencyUrl);

            // Add all agencies
            foreach (var agencyData in agencies)
            {
                var agency = Agency.Create(
                    network.Id,
                    agencyData.AgencyId ?? agencyData.AgencyName,
                    agencyData.AgencyName,
                    agencyData.AgencyUrl,
                    agencyData.AgencyTimezone,
                    agencyData.AgencyLang,
                    agencyData.AgencyPhone,
                    agencyData.AgencyFareUrl,
                    agencyData.AgencyEmail);

                network.AddAgency(agency);
            }

            // Read stops.txt (required)
            var stopsEntry = archive.GetEntry("stops.txt")
                ?? throw new InvalidOperationException("Missing required file: stops.txt");

            var stops = await ReadCsvFileAsync<GtfsStop>(stopsEntry, cancellationToken);
            var stopDictionary = new Dictionary<string, Stop>();

            foreach (var stopData in stops)
            {
                GeoLocation? location = null;
                if (stopData.StopLat.HasValue && stopData.StopLon.HasValue)
                {
                    location = GeoLocation.Create(stopData.StopLat.Value, stopData.StopLon.Value);
                }

                var stop = Stop.Create(
                    network.Id,
                    stopData.StopId,
                    stopData.StopName,
                    location,
                    stopData.StopCode,
                    stopData.StopDesc,
                    stopData.StopUrl,
                    (LocationType)(stopData.LocationType ?? 0),
                    null, // Parent station will be linked later
                    stopData.StopTimezone,
                    stopData.WheelchairBoarding,
                    stopData.PlatformCode,
                    stopData.ZoneId);

                network.AddStop(stop);
                stopDictionary[stopData.StopId] = stop;
            }

            // Read routes.txt (required)
            var routesEntry = archive.GetEntry("routes.txt")
                ?? throw new InvalidOperationException("Missing required file: routes.txt");

            var routes = await ReadCsvFileAsync<GtfsRoute>(routesEntry, cancellationToken);
            var routeDictionary = new Dictionary<string, Route>();

            foreach (var routeData in routes)
            {
                var route = Route.Create(
                    network.Id,
                    routeData.RouteId,
                    (RouteType)routeData.RouteType,
                    null, // Agency ID will be resolved later if needed
                    routeData.RouteShortName,
                    routeData.RouteLongName,
                    routeData.RouteDesc,
                    routeData.RouteUrl,
                    routeData.RouteColor,
                    routeData.RouteTextColor,
                    routeData.RouteSortOrder);

                network.AddRoute(route);
                routeDictionary[routeData.RouteId] = route;
            }

            // Read trips.txt (required)
            var tripsEntry = archive.GetEntry("trips.txt")
                ?? throw new InvalidOperationException("Missing required file: trips.txt");

            var trips = await ReadCsvFileAsync<GtfsTrip>(tripsEntry, cancellationToken);
            var tripDictionary = new Dictionary<string, Trip>();

            foreach (var tripData in trips)
            {
                if (!routeDictionary.TryGetValue(tripData.RouteId, out var route))
                {
                    _logger.LogWarning("Route not found for trip: {TripId}", tripData.TripId);
                    continue;
                }

                var trip = Trip.Create(
                    network.Id,
                    route.Id,
                    tripData.TripId,
                    tripData.ServiceId,
                    tripData.TripHeadsign,
                    tripData.TripShortName,
                    tripData.DirectionId,
                    tripData.BlockId,
                    tripData.ShapeId,
                    tripData.WheelchairAccessible,
                    tripData.BikesAllowed);

                network.AddTrip(trip);
                route.AddTrip(trip);
                tripDictionary[tripData.TripId] = trip;
            }

            // Read stop_times.txt (required)
            var stopTimesEntry = archive.GetEntry("stop_times.txt")
                ?? throw new InvalidOperationException("Missing required file: stop_times.txt");

            var stopTimes = await ReadCsvFileAsync<GtfsStopTime>(stopTimesEntry, cancellationToken);

            foreach (var stopTimeData in stopTimes)
            {
                if (!tripDictionary.TryGetValue(stopTimeData.TripId, out var trip))
                {
                    _logger.LogWarning("Trip not found for stop time: {TripId}", stopTimeData.TripId);
                    continue;
                }

                if (!stopDictionary.TryGetValue(stopTimeData.StopId, out var stop))
                {
                    _logger.LogWarning("Stop not found for stop time: {StopId}", stopTimeData.StopId);
                    continue;
                }

                var arrivalTime = ParseGtfsTime(stopTimeData.ArrivalTime);
                var departureTime = ParseGtfsTime(stopTimeData.DepartureTime);

                var stopTime = StopTime.Create(
                    trip.Id,
                    stop.Id,
                    arrivalTime,
                    departureTime,
                    stopTimeData.StopSequence,
                    stopTimeData.StopHeadsign,
                    stopTimeData.PickupType ?? 0,
                    stopTimeData.DropOffType ?? 0,
                    stopTimeData.ContinuousPickup == 0,
                    stopTimeData.ContinuousDropOff == 0,
                    stopTimeData.ShapeDistTraveled,
                    stopTimeData.Timepoint != 0);

                trip.AddStopTime(stopTime);
            }

            // Read calendar.txt (optional - but one of calendar.txt or calendar_dates.txt is required)
            var calendarEntry = archive.GetEntry("calendar.txt");
            if (calendarEntry != null)
            {
                var calendars = await ReadCsvFileAsync<GtfsCalendar>(calendarEntry, cancellationToken);
                foreach (var calendarData in calendars)
                {
                    var calendar = Calendar.Create(
                        network.Id,
                        calendarData.ServiceId,
                        calendarData.Monday == 1,
                        calendarData.Tuesday == 1,
                        calendarData.Wednesday == 1,
                        calendarData.Thursday == 1,
                        calendarData.Friday == 1,
                        calendarData.Saturday == 1,
                        calendarData.Sunday == 1,
                        ParseGtfsDate(calendarData.StartDate),
                        ParseGtfsDate(calendarData.EndDate));

                    network.AddCalendar(calendar);
                }
                _logger.LogInformation("Parsed {Count} calendar entries", calendars.Count);
            }

            // Read calendar_dates.txt (optional)
            var calendarDatesEntry = archive.GetEntry("calendar_dates.txt");
            if (calendarDatesEntry != null)
            {
                var calendarDates = await ReadCsvFileAsync<GtfsCalendarDate>(calendarDatesEntry, cancellationToken);
                foreach (var calendarDateData in calendarDates)
                {
                    var calendarDate = CalendarDate.Create(
                        network.Id,
                        calendarDateData.ServiceId,
                        ParseGtfsDate(calendarDateData.Date),
                        calendarDateData.ExceptionType);

                    network.AddCalendarDate(calendarDate);
                }
                _logger.LogInformation("Parsed {Count} calendar date exceptions", calendarDates.Count);
            }

            // Read shapes.txt (optional)
            var shapesEntry = archive.GetEntry("shapes.txt");
            if (shapesEntry != null)
            {
                var shapes = await ReadCsvFileAsync<GtfsShape>(shapesEntry, cancellationToken);
                foreach (var shapeData in shapes)
                {
                    var shape = Shape.Create(
                        network.Id,
                        shapeData.ShapeId,
                        shapeData.ShapePtLat,
                        shapeData.ShapePtLon,
                        shapeData.ShapePtSequence,
                        shapeData.ShapeDistTraveled);

                    network.AddShape(shape);
                }
                _logger.LogInformation("Parsed {Count} shape points", shapes.Count);
            }

            // Read frequencies.txt (optional)
            var frequenciesEntry = archive.GetEntry("frequencies.txt");
            if (frequenciesEntry != null)
            {
                var frequencies = await ReadCsvFileAsync<GtfsFrequency>(frequenciesEntry, cancellationToken);
                foreach (var frequencyData in frequencies)
                {
                    if (!tripDictionary.TryGetValue(frequencyData.TripId, out var trip))
                    {
                        _logger.LogWarning("Trip not found for frequency: {TripId}", frequencyData.TripId);
                        continue;
                    }

                    var frequency = Frequency.Create(
                        network.Id,
                        trip.Id,
                        frequencyData.TripId,
                        ParseGtfsTime(frequencyData.StartTime),
                        ParseGtfsTime(frequencyData.EndTime),
                        frequencyData.HeadwaySecs,
                        frequencyData.ExactTimes);

                    network.AddFrequency(frequency);
                }
                _logger.LogInformation("Parsed {Count} frequencies", frequencies.Count);
            }

            // Read transfers.txt (optional)
            var transfersEntry = archive.GetEntry("transfers.txt");
            if (transfersEntry != null)
            {
                var transfers = await ReadCsvFileAsync<GtfsTransfer>(transfersEntry, cancellationToken);
                foreach (var transferData in transfers)
                {
                    if (!stopDictionary.TryGetValue(transferData.FromStopId, out var fromStop) ||
                        !stopDictionary.TryGetValue(transferData.ToStopId, out var toStop))
                    {
                        _logger.LogWarning("Stop not found for transfer: {FromStopId} -> {ToStopId}",
                            transferData.FromStopId, transferData.ToStopId);
                        continue;
                    }

                    var transfer = Transfer.Create(
                        network.Id,
                        fromStop.Id,
                        transferData.FromStopId,
                        toStop.Id,
                        transferData.ToStopId,
                        transferData.TransferType ?? 0,
                        transferData.MinTransferTime);

                    network.AddTransfer(transfer);
                }
                _logger.LogInformation("Parsed {Count} transfers", transfers.Count);
            }

            // Read pathways.txt (optional)
            var pathwaysEntry = archive.GetEntry("pathways.txt");
            if (pathwaysEntry != null)
            {
                var pathways = await ReadCsvFileAsync<GtfsPathway>(pathwaysEntry, cancellationToken);
                foreach (var pathwayData in pathways)
                {
                    if (!stopDictionary.TryGetValue(pathwayData.FromStopId, out var fromStop) ||
                        !stopDictionary.TryGetValue(pathwayData.ToStopId, out var toStop))
                    {
                        _logger.LogWarning("Stop not found for pathway: {FromStopId} -> {ToStopId}",
                            pathwayData.FromStopId, pathwayData.ToStopId);
                        continue;
                    }

                    var pathway = Pathway.Create(
                        network.Id,
                        pathwayData.PathwayId,
                        fromStop.Id,
                        pathwayData.FromStopId,
                        toStop.Id,
                        pathwayData.ToStopId,
                        pathwayData.PathwayMode,
                        pathwayData.IsBidirectional == 1,
                        pathwayData.Length,
                        pathwayData.TraversalTime,
                        pathwayData.StairCount,
                        pathwayData.MaxSlope,
                        pathwayData.MinWidth,
                        pathwayData.SignpostedAs,
                        pathwayData.ReversedSignpostedAs);

                    network.AddPathway(pathway);
                }
                _logger.LogInformation("Parsed {Count} pathways", pathways.Count);
            }

            // Read levels.txt (optional)
            var levelsEntry = archive.GetEntry("levels.txt");
            if (levelsEntry != null)
            {
                var levels = await ReadCsvFileAsync<GtfsLevel>(levelsEntry, cancellationToken);
                foreach (var levelData in levels)
                {
                    var level = Level.Create(
                        network.Id,
                        levelData.LevelId,
                        levelData.LevelIndex,
                        levelData.LevelName);

                    network.AddLevel(level);
                }
                _logger.LogInformation("Parsed {Count} levels", levels.Count);
            }

            // Read feed_info.txt (optional)
            var feedInfoEntry = archive.GetEntry("feed_info.txt");
            if (feedInfoEntry != null)
            {
                var feedInfos = await ReadCsvFileAsync<GtfsFeedInfo>(feedInfoEntry, cancellationToken);
                if (feedInfos.Any())
                {
                    var feedInfoData = feedInfos.First();
                    var feedInfo = FeedInfo.Create(
                        network.Id,
                        feedInfoData.FeedPublisherName,
                        feedInfoData.FeedPublisherUrl,
                        feedInfoData.FeedLang,
                        feedInfoData.DefaultLang,
                        !string.IsNullOrWhiteSpace(feedInfoData.FeedStartDate) ? ParseGtfsDate(feedInfoData.FeedStartDate) : null,
                        !string.IsNullOrWhiteSpace(feedInfoData.FeedEndDate) ? ParseGtfsDate(feedInfoData.FeedEndDate) : null,
                        feedInfoData.FeedVersion,
                        feedInfoData.FeedContactEmail,
                        feedInfoData.FeedContactUrl);

                    network.SetFeedInfo(feedInfo);
                    _logger.LogInformation("Parsed feed info");
                }
            }

            // Read fare_attributes.txt (optional)
            var fareAttributesEntry = archive.GetEntry("fare_attributes.txt");
            if (fareAttributesEntry != null)
            {
                var fareAttributes = await ReadCsvFileAsync<GtfsFareAttribute>(fareAttributesEntry, cancellationToken);
                var fareAttributeDictionary = new Dictionary<string, FareAttribute>();

                foreach (var fareAttrData in fareAttributes)
                {
                    var fareAttribute = FareAttribute.Create(
                        network.Id,
                        fareAttrData.FareId,
                        fareAttrData.Price,
                        fareAttrData.CurrencyType,
                        fareAttrData.PaymentMethod,
                        fareAttrData.Transfers,
                        null, // AgencyId can be resolved later if needed
                        fareAttrData.TransferDuration);

                    network.AddFareAttribute(fareAttribute);
                    fareAttributeDictionary[fareAttrData.FareId] = fareAttribute;
                }
                _logger.LogInformation("Parsed {Count} fare attributes", fareAttributes.Count);

                // Read fare_rules.txt (optional, depends on fare_attributes)
                var fareRulesEntry = archive.GetEntry("fare_rules.txt");
                if (fareRulesEntry != null)
                {
                    var fareRules = await ReadCsvFileAsync<GtfsFareRule>(fareRulesEntry, cancellationToken);
                    foreach (var fareRuleData in fareRules)
                    {
                        if (!fareAttributeDictionary.TryGetValue(fareRuleData.FareId, out var fareAttribute))
                        {
                            _logger.LogWarning("Fare attribute not found: {FareId}", fareRuleData.FareId);
                            continue;
                        }

                        Guid? routeId = null;
                        if (!string.IsNullOrWhiteSpace(fareRuleData.RouteId) &&
                            routeDictionary.TryGetValue(fareRuleData.RouteId, out var route))
                        {
                            routeId = route.Id;
                        }

                        var fareRule = FareRule.Create(
                            network.Id,
                            fareAttribute.Id,
                            fareRuleData.FareId,
                            routeId,
                            fareRuleData.RouteId,
                            fareRuleData.OriginId,
                            fareRuleData.DestinationId,
                            fareRuleData.ContainsId);

                        network.AddFareRule(fareRule);
                    }
                    _logger.LogInformation("Parsed {Count} fare rules", fareRules.Count);
                }
            }

            // Read attributions.txt (optional)
            var attributionsEntry = archive.GetEntry("attributions.txt");
            if (attributionsEntry != null)
            {
                var attributions = await ReadCsvFileAsync<GtfsAttribution>(attributionsEntry, cancellationToken);
                foreach (var attributionData in attributions)
                {
                    var attribution = Attribution.Create(
                        network.Id,
                        attributionData.OrganizationName,
                        attributionData.AttributionId,
                        null, // AgencyId, RouteId, TripId can be resolved later if needed
                        null,
                        null,
                        attributionData.IsProducer,
                        attributionData.IsOperator,
                        attributionData.IsAuthority,
                        attributionData.AttributionUrl,
                        attributionData.AttributionEmail,
                        attributionData.AttributionPhone);

                    network.AddAttribution(attribution);
                }
                _logger.LogInformation("Parsed {Count} attributions", attributions.Count);
            }

            // Read translations.txt (optional)
            var translationsEntry = archive.GetEntry("translations.txt");
            if (translationsEntry != null)
            {
                var translations = await ReadCsvFileAsync<GtfsTranslation>(translationsEntry, cancellationToken);
                foreach (var translationData in translations)
                {
                    var translation = Translation.Create(
                        network.Id,
                        translationData.TableName,
                        translationData.FieldName,
                        translationData.Language,
                        translationData.Translation,
                        translationData.RecordId,
                        translationData.RecordSubId,
                        translationData.FieldValue);

                    network.AddTranslation(translation);
                }
                _logger.LogInformation("Parsed {Count} translations", translations.Count);
            }

            _logger.LogInformation(
                "Parsed GTFS feed successfully: {Agencies} agencies, {Routes} routes, {Stops} stops, {Trips} trips",
                network.Agencies.Count,
                network.Routes.Count,
                network.Stops.Count,
                network.Trips.Count);

            return network;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing GTFS feed: {FilePath}", filePath);
            throw;
        }
    }

    public async Task<bool> ValidateAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var errors = await GetValidationErrorsAsync(filePath, cancellationToken);
        return !errors.Any();
    }

    public async Task<IReadOnlyList<string>> GetValidationErrorsAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();

        try
        {
            using var archive = ZipFile.OpenRead(filePath);

            // Check required files
            var requiredFiles = new[] { "agency.txt", "stops.txt", "routes.txt", "trips.txt", "stop_times.txt" };

            foreach (var file in requiredFiles)
            {
                if (archive.GetEntry(file) == null)
                {
                    errors.Add($"Missing required file: {file}");
                }
            }

            if (errors.Any())
                return errors;

            // Validate agency.txt
            var agencyEntry = archive.GetEntry("agency.txt")!;
            var agencies = await ReadCsvFileAsync<GtfsAgency>(agencyEntry, cancellationToken);

            if (!agencies.Any())
            {
                errors.Add("agency.txt contains no records");
            }

            // Additional validation can be added here
        }
        catch (Exception ex)
        {
            errors.Add($"Error reading GTFS file: {ex.Message}");
        }

        return errors;
    }

    private static int ParseGtfsTime(string timeString)
    {
        var parts = timeString.Split(':');
        if (parts.Length != 3)
            throw new FormatException($"Invalid time format: {timeString}");

        var hours = int.Parse(parts[0]);
        var minutes = int.Parse(parts[1]);
        var seconds = int.Parse(parts[2]);

        return hours * 3600 + minutes * 60 + seconds;
    }

    private static DateOnly ParseGtfsDate(string dateString)
    {
        // GTFS dates are in YYYYMMDD format
        if (string.IsNullOrWhiteSpace(dateString) || dateString.Length != 8)
            throw new FormatException($"Invalid date format: {dateString}");

        return DateOnly.ParseExact(dateString, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
    }

    private async Task<List<T>> ReadCsvFileAsync<T>(ZipArchiveEntry entry, CancellationToken cancellationToken)
    {
        using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            TrimOptions = TrimOptions.Trim
        });

        var records = new List<T>();
        await foreach (var record in csv.GetRecordsAsync<T>(cancellationToken))
        {
            records.Add(record);
        }

        return records;
    }
}

// GTFS CSV mapping classes
internal sealed class GtfsAgency
{
    public string? AgencyId { get; set; }
    public string AgencyName { get; set; } = string.Empty;
    public string AgencyUrl { get; set; } = string.Empty;
    public string AgencyTimezone { get; set; } = string.Empty;
    public string? AgencyLang { get; set; }
    public string? AgencyPhone { get; set; }
    public string? AgencyFareUrl { get; set; }
    public string? AgencyEmail { get; set; }
}

internal sealed class GtfsStop
{
    public string StopId { get; set; } = string.Empty;
    public string? StopCode { get; set; }
    public string StopName { get; set; } = string.Empty;
    public string? StopDesc { get; set; }
    public double? StopLat { get; set; }
    public double? StopLon { get; set; }
    public string? ZoneId { get; set; }
    public string? StopUrl { get; set; }
    public int? LocationType { get; set; }
    public string? ParentStation { get; set; }
    public string? StopTimezone { get; set; }
    public int? WheelchairBoarding { get; set; }
    public string? PlatformCode { get; set; }
}

internal sealed class GtfsRoute
{
    public string RouteId { get; set; } = string.Empty;
    public string? AgencyId { get; set; }
    public string? RouteShortName { get; set; }
    public string? RouteLongName { get; set; }
    public string? RouteDesc { get; set; }
    public int RouteType { get; set; }
    public string? RouteUrl { get; set; }
    public string? RouteColor { get; set; }
    public string? RouteTextColor { get; set; }
    public int? RouteSortOrder { get; set; }
}

internal sealed class GtfsTrip
{
    public string RouteId { get; set; } = string.Empty;
    public string ServiceId { get; set; } = string.Empty;
    public string TripId { get; set; } = string.Empty;
    public string? TripHeadsign { get; set; }
    public string? TripShortName { get; set; }
    public int? DirectionId { get; set; }
    public string? BlockId { get; set; }
    public string? ShapeId { get; set; }
    public int? WheelchairAccessible { get; set; }
    public int? BikesAllowed { get; set; }
}

internal sealed class GtfsStopTime
{
    public string TripId { get; set; } = string.Empty;
    public string ArrivalTime { get; set; } = string.Empty;
    public string DepartureTime { get; set; } = string.Empty;
    public string StopId { get; set; } = string.Empty;
    public int StopSequence { get; set; }
    public string? StopHeadsign { get; set; }
    public int? PickupType { get; set; }
    public int? DropOffType { get; set; }
    public int? ContinuousPickup { get; set; }
    public int? ContinuousDropOff { get; set; }
    public double? ShapeDistTraveled { get; set; }
    public int? Timepoint { get; set; }
}

internal sealed class GtfsCalendar
{
    public string ServiceId { get; set; } = string.Empty;
    public int Monday { get; set; }
    public int Tuesday { get; set; }
    public int Wednesday { get; set; }
    public int Thursday { get; set; }
    public int Friday { get; set; }
    public int Saturday { get; set; }
    public int Sunday { get; set; }
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
}

internal sealed class GtfsCalendarDate
{
    public string ServiceId { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public int ExceptionType { get; set; }
}

internal sealed class GtfsShape
{
    public string ShapeId { get; set; } = string.Empty;
    public double ShapePtLat { get; set; }
    public double ShapePtLon { get; set; }
    public int ShapePtSequence { get; set; }
    public double? ShapeDistTraveled { get; set; }
}

internal sealed class GtfsFrequency
{
    public string TripId { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public int HeadwaySecs { get; set; }
    public int? ExactTimes { get; set; }
}

internal sealed class GtfsTransfer
{
    public string FromStopId { get; set; } = string.Empty;
    public string ToStopId { get; set; } = string.Empty;
    public int? TransferType { get; set; }
    public int? MinTransferTime { get; set; }
    public string? FromRouteId { get; set; }
    public string? ToRouteId { get; set; }
    public string? FromTripId { get; set; }
    public string? ToTripId { get; set; }
}

internal sealed class GtfsPathway
{
    public string PathwayId { get; set; } = string.Empty;
    public string FromStopId { get; set; } = string.Empty;
    public string ToStopId { get; set; } = string.Empty;
    public int PathwayMode { get; set; }
    public int IsBidirectional { get; set; }
    public double? Length { get; set; }
    public int? TraversalTime { get; set; }
    public int? StairCount { get; set; }
    public double? MaxSlope { get; set; }
    public double? MinWidth { get; set; }
    public string? SignpostedAs { get; set; }
    public string? ReversedSignpostedAs { get; set; }
}

internal sealed class GtfsLevel
{
    public string LevelId { get; set; } = string.Empty;
    public double LevelIndex { get; set; }
    public string? LevelName { get; set; }
}

internal sealed class GtfsFeedInfo
{
    public string FeedPublisherName { get; set; } = string.Empty;
    public string FeedPublisherUrl { get; set; } = string.Empty;
    public string FeedLang { get; set; } = string.Empty;
    public string? DefaultLang { get; set; }
    public string? FeedStartDate { get; set; }
    public string? FeedEndDate { get; set; }
    public string? FeedVersion { get; set; }
    public string? FeedContactEmail { get; set; }
    public string? FeedContactUrl { get; set; }
}

internal sealed class GtfsFareAttribute
{
    public string FareId { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string CurrencyType { get; set; } = string.Empty;
    public int PaymentMethod { get; set; }
    public int? Transfers { get; set; }
    public string? AgencyId { get; set; }
    public int? TransferDuration { get; set; }
}

internal sealed class GtfsFareRule
{
    public string FareId { get; set; } = string.Empty;
    public string? RouteId { get; set; }
    public string? OriginId { get; set; }
    public string? DestinationId { get; set; }
    public string? ContainsId { get; set; }
}

internal sealed class GtfsAttribution
{
    public string? AttributionId { get; set; }
    public string? AgencyId { get; set; }
    public string? RouteId { get; set; }
    public string? TripId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public int? IsProducer { get; set; }
    public int? IsOperator { get; set; }
    public int? IsAuthority { get; set; }
    public string? AttributionUrl { get; set; }
    public string? AttributionEmail { get; set; }
    public string? AttributionPhone { get; set; }
}

internal sealed class GtfsTranslation
{
    public string TableName { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string Translation { get; set; } = string.Empty;
    public string? RecordId { get; set; }
    public string? RecordSubId { get; set; }
    public string? FieldValue { get; set; }
}
