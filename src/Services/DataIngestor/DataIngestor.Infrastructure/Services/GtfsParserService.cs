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
