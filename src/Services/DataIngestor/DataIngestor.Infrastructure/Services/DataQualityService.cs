using DataIngestor.Infrastructure.Models;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DataIngestor.Infrastructure.Services;

/// <summary>
/// Service for comprehensive GTFS data quality validation
/// Implements business rules and data quality checks beyond basic structural validation
/// </summary>
public interface IDataQualityService
{
    Task<DataQualityReport> ValidateAsync(string extractPath, CancellationToken cancellationToken = default);
}

public class DataQualityService : IDataQualityService
{
    private readonly ILogger<DataQualityService> _logger;

    // France mainland coordinates: 42°N to 51°N, -5°E to 10°E
    private const double FRANCE_MIN_LAT = 41.0;
    private const double FRANCE_MAX_LAT = 51.5;
    private const double FRANCE_MIN_LON = -5.5;
    private const double FRANCE_MAX_LON = 10.0;

    // DOM-TOM coordinates ranges
    private static readonly Dictionary<string, (double minLat, double maxLat, double minLon, double maxLon)> DomTomRegions = new()
    {
        ["Guadeloupe"] = (15.8, 16.5, -61.9, -61.0),
        ["Martinique"] = (14.4, 14.9, -61.3, -60.8),
        ["Guyane"] = (2.1, 5.8, -54.6, -51.6),
        ["Réunion"] = (-21.4, -20.9, 55.2, 55.8),
        ["Mayotte"] = (-13.0, -12.6, 45.0, 45.3),
        ["Nouvelle-Calédonie"] = (-22.7, -19.5, 163.0, 168.0),
        ["Polynésie"] = (-28.0, -7.9, -154.6, -134.9)
    };

    public DataQualityService(ILogger<DataQualityService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<DataQualityReport> ValidateAsync(string extractPath, CancellationToken cancellationToken = default)
    {
        var report = new DataQualityReport();

        try
        {
            _logger.LogInformation("Starting data quality validation for GTFS feed at {Path}", extractPath);

            // Validate stops (coordinates, naming, duplicates)
            await ValidateStopsAsync(extractPath, report, cancellationToken);

            // Validate stop times (coherent times, valid references)
            await ValidateStopTimesAsync(extractPath, report, cancellationToken);

            // Validate routes (valid types, colors, naming)
            await ValidateRoutesAsync(extractPath, report, cancellationToken);

            // Validate trips (valid references)
            await ValidateTripsAsync(extractPath, report, cancellationToken);

            // Validate calendar/calendar_dates (coherent dates)
            await ValidateCalendarAsync(extractPath, report, cancellationToken);

            // Validate agency (URLs, timezone, email)
            await ValidateAgencyAsync(extractPath, report, cancellationToken);

            // Calculate quality score
            report.QualityScore = CalculateQualityScore(report);

            _logger.LogInformation(
                "Data quality validation completed. Score: {Score}/100, Errors: {ErrorCount}, Warnings: {WarningCount}, Info: {InfoCount}",
                report.QualityScore,
                report.Errors.Count,
                report.Warnings.Count,
                report.InfoMessages.Count);

            return report;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during data quality validation");
            report.Errors.Add(new DataQualityIssue
            {
                Severity = IssueSeverity.Critical,
                Category = "System",
                Message = $"Validation system error: {ex.Message}",
                FilePath = extractPath
            });
            report.QualityScore = 0;
            return report;
        }
    }

    private async Task ValidateStopsAsync(string extractPath, DataQualityReport report, CancellationToken cancellationToken)
    {
        var stopsFile = Path.Combine(extractPath, "stops.txt");
        if (!File.Exists(stopsFile))
        {
            report.Errors.Add(new DataQualityIssue
            {
                Severity = IssueSeverity.Critical,
                Category = "Stops",
                Message = "stops.txt file is missing",
                FilePath = stopsFile
            });
            return;
        }

        var stopIds = new HashSet<string>();
        var duplicateStops = new Dictionary<string, int>();
        var lineNumber = 0;

        using var reader = new StreamReader(stopsFile);
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            report.Errors.Add(CreateIssue(IssueSeverity.Critical, "Stops", "stops.txt has no header", stopsFile, 0));
            return;
        }

        var headers = headerLine.Split(',');
        var stopIdIndex = Array.IndexOf(headers, "stop_id");
        var stopNameIndex = Array.IndexOf(headers, "stop_name");
        var stopLatIndex = Array.IndexOf(headers, "stop_lat");
        var stopLonIndex = Array.IndexOf(headers, "stop_lon");

        if (stopIdIndex < 0 || stopLatIndex < 0 || stopLonIndex < 0)
        {
            report.Errors.Add(CreateIssue(IssueSeverity.Critical, "Stops", "stops.txt missing required columns", stopsFile, 0));
            return;
        }

        while (!reader.EndOfStream)
        {
            lineNumber++;
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = line.Split(',');
            if (fields.Length <= Math.Max(stopIdIndex, Math.Max(stopLatIndex, stopLonIndex))) continue;

            var stopId = fields[stopIdIndex];
            var stopName = stopNameIndex >= 0 && fields.Length > stopNameIndex ? fields[stopNameIndex] : "";
            var latStr = fields[stopLatIndex];
            var lonStr = fields[stopLonIndex];

            // Check duplicates
            if (!stopIds.Add(stopId))
            {
                duplicateStops[stopId] = duplicateStops.GetValueOrDefault(stopId, 1) + 1;
            }

            // Validate coordinates
            if (double.TryParse(latStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) &&
                double.TryParse(lonStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
            {
                // Check if coordinates are valid GPS coordinates
                if (lat < -90 || lat > 90 || lon < -180 || lon > 180)
                {
                    report.Errors.Add(CreateIssue(
                        IssueSeverity.High,
                        "Stops",
                        $"Stop {stopId} has invalid GPS coordinates: lat={lat}, lon={lon}",
                        stopsFile,
                        lineNumber));
                }
                // Check if coordinates are in France or DOM-TOM
                else if (!IsInFrance(lat, lon) && !IsInDomTom(lat, lon))
                {
                    report.Warnings.Add(CreateIssue(
                        IssueSeverity.Medium,
                        "Stops",
                        $"Stop {stopId} coordinates outside France/DOM-TOM: lat={lat}, lon={lon}",
                        stopsFile,
                        lineNumber));
                }
                // Check for coordinates at (0,0) - common error
                else if (Math.Abs(lat) < 0.001 && Math.Abs(lon) < 0.001)
                {
                    report.Errors.Add(CreateIssue(
                        IssueSeverity.High,
                        "Stops",
                        $"Stop {stopId} has coordinates at (0,0) - likely error",
                        stopsFile,
                        lineNumber));
                }
            }
            else
            {
                report.Errors.Add(CreateIssue(
                    IssueSeverity.High,
                    "Stops",
                    $"Stop {stopId} has invalid coordinate format: lat={latStr}, lon={lonStr}",
                    stopsFile,
                    lineNumber));
            }

            // Validate stop name
            if (string.IsNullOrWhiteSpace(stopName))
            {
                report.Warnings.Add(CreateIssue(
                    IssueSeverity.Low,
                    "Stops",
                    $"Stop {stopId} has no name",
                    stopsFile,
                    lineNumber));
            }
        }

        // Report duplicates
        foreach (var (stopId, count) in duplicateStops)
        {
            report.Errors.Add(CreateIssue(
                IssueSeverity.High,
                "Stops",
                $"Stop ID {stopId} appears {count} times (duplicate)",
                stopsFile,
                0));
        }

        report.InfoMessages.Add($"Validated {lineNumber} stops, found {stopIds.Count} unique stop IDs");
    }

    private async Task ValidateStopTimesAsync(string extractPath, DataQualityReport report, CancellationToken cancellationToken)
    {
        var stopTimesFile = Path.Combine(extractPath, "stop_times.txt");
        if (!File.Exists(stopTimesFile))
        {
            report.Errors.Add(CreateIssue(IssueSeverity.Critical, "StopTimes", "stop_times.txt is missing", stopTimesFile, 0));
            return;
        }

        var lineNumber = 0;
        var previousTripId = "";
        var previousDepartureTime = TimeSpan.Zero;

        using var reader = new StreamReader(stopTimesFile);
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            report.Errors.Add(CreateIssue(IssueSeverity.Critical, "StopTimes", "stop_times.txt has no header", stopTimesFile, 0));
            return;
        }

        var headers = headerLine.Split(',');
        var tripIdIndex = Array.IndexOf(headers, "trip_id");
        var arrivalTimeIndex = Array.IndexOf(headers, "arrival_time");
        var departureTimeIndex = Array.IndexOf(headers, "departure_time");

        if (tripIdIndex < 0 || arrivalTimeIndex < 0 || departureTimeIndex < 0)
        {
            report.Errors.Add(CreateIssue(IssueSeverity.Critical, "StopTimes", "stop_times.txt missing required columns", stopTimesFile, 0));
            return;
        }

        while (!reader.EndOfStream)
        {
            lineNumber++;
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = line.Split(',');
            if (fields.Length <= Math.Max(tripIdIndex, Math.Max(arrivalTimeIndex, departureTimeIndex))) continue;

            var tripId = fields[tripIdIndex];
            var arrivalTimeStr = fields[arrivalTimeIndex];
            var departureTimeStr = fields[departureTimeIndex];

            // Validate time format and coherence
            if (TryParseGtfsTime(arrivalTimeStr, out var arrivalTime) &&
                TryParseGtfsTime(departureTimeStr, out var departureTime))
            {
                // Arrival should be <= departure
                if (arrivalTime > departureTime)
                {
                    report.Errors.Add(CreateIssue(
                        IssueSeverity.High,
                        "StopTimes",
                        $"Trip {tripId}: arrival time ({arrivalTimeStr}) is after departure time ({departureTimeStr})",
                        stopTimesFile,
                        lineNumber));
                }

                // Check for same trip: times should be increasing
                if (tripId == previousTripId && departureTime < previousDepartureTime)
                {
                    report.Warnings.Add(CreateIssue(
                        IssueSeverity.Medium,
                        "StopTimes",
                        $"Trip {tripId}: departure times not in chronological order (line {lineNumber})",
                        stopTimesFile,
                        lineNumber));
                }

                // Check for unrealistic travel times (> 24 hours)
                if (departureTime.TotalHours > 48)
                {
                    report.Warnings.Add(CreateIssue(
                        IssueSeverity.Low,
                        "StopTimes",
                        $"Trip {tripId}: departure time > 48 hours ({departureTimeStr}) - verify if correct",
                        stopTimesFile,
                        lineNumber));
                }

                previousTripId = tripId;
                previousDepartureTime = departureTime;
            }
            else
            {
                report.Errors.Add(CreateIssue(
                    IssueSeverity.High,
                    "StopTimes",
                    $"Trip {tripId}: invalid time format - arrival={arrivalTimeStr}, departure={departureTimeStr}",
                    stopTimesFile,
                    lineNumber));
            }
        }

        report.InfoMessages.Add($"Validated {lineNumber} stop times");
    }

    private async Task ValidateRoutesAsync(string extractPath, DataQualityReport report, CancellationToken cancellationToken)
    {
        var routesFile = Path.Combine(extractPath, "routes.txt");
        if (!File.Exists(routesFile)) return;

        var lineNumber = 0;
        var routeIds = new HashSet<string>();

        using var reader = new StreamReader(routesFile);
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(headerLine)) return;

        var headers = headerLine.Split(',');
        var routeIdIndex = Array.IndexOf(headers, "route_id");
        var routeTypeIndex = Array.IndexOf(headers, "route_type");
        var routeColorIndex = Array.IndexOf(headers, "route_color");

        while (!reader.EndOfStream)
        {
            lineNumber++;
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = line.Split(',');
            if (fields.Length <= routeIdIndex) continue;

            var routeId = fields[routeIdIndex];

            // Check duplicates
            if (!routeIds.Add(routeId))
            {
                report.Errors.Add(CreateIssue(
                    IssueSeverity.High,
                    "Routes",
                    $"Route ID {routeId} appears multiple times (duplicate)",
                    routesFile,
                    lineNumber));
            }

            // Validate route type
            if (routeTypeIndex >= 0 && fields.Length > routeTypeIndex)
            {
                if (int.TryParse(fields[routeTypeIndex], out var routeType))
                {
                    // Valid GTFS route types: 0-7, 11-12, 100-1700
                    if (routeType < 0 || (routeType > 7 && routeType < 11) || (routeType > 12 && routeType < 100) || routeType > 1700)
                    {
                        report.Warnings.Add(CreateIssue(
                            IssueSeverity.Low,
                            "Routes",
                            $"Route {routeId} has non-standard route_type: {routeType}",
                            routesFile,
                            lineNumber));
                    }
                }
            }

            // Validate color format (if present)
            if (routeColorIndex >= 0 && fields.Length > routeColorIndex)
            {
                var color = fields[routeColorIndex];
                if (!string.IsNullOrWhiteSpace(color) && !Regex.IsMatch(color, "^[0-9A-Fa-f]{6}$"))
                {
                    report.Warnings.Add(CreateIssue(
                        IssueSeverity.Low,
                        "Routes",
                        $"Route {routeId} has invalid color format: {color} (should be 6-digit hex)",
                        routesFile,
                        lineNumber));
                }
            }
        }

        report.InfoMessages.Add($"Validated {lineNumber} routes, found {routeIds.Count} unique route IDs");
    }

    private async Task ValidateTripsAsync(string extractPath, DataQualityReport report, CancellationToken cancellationToken)
    {
        var tripsFile = Path.Combine(extractPath, "trips.txt");
        if (!File.Exists(tripsFile)) return;

        var tripIds = new HashSet<string>();
        var lineNumber = 0;

        using var reader = new StreamReader(tripsFile);
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(headerLine)) return;

        var headers = headerLine.Split(',');
        var tripIdIndex = Array.IndexOf(headers, "trip_id");

        while (!reader.EndOfStream)
        {
            lineNumber++;
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = line.Split(',');
            if (fields.Length <= tripIdIndex) continue;

            var tripId = fields[tripIdIndex];

            if (!tripIds.Add(tripId))
            {
                report.Errors.Add(CreateIssue(
                    IssueSeverity.High,
                    "Trips",
                    $"Trip ID {tripId} appears multiple times (duplicate)",
                    tripsFile,
                    lineNumber));
            }
        }

        report.InfoMessages.Add($"Validated {lineNumber} trips, found {tripIds.Count} unique trip IDs");
    }

    private async Task ValidateCalendarAsync(string extractPath, DataQualityReport report, CancellationToken cancellationToken)
    {
        var calendarFile = Path.Combine(extractPath, "calendar.txt");
        if (!File.Exists(calendarFile)) return;

        var lineNumber = 0;

        using var reader = new StreamReader(calendarFile);
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(headerLine)) return;

        var headers = headerLine.Split(',');
        var startDateIndex = Array.IndexOf(headers, "start_date");
        var endDateIndex = Array.IndexOf(headers, "end_date");

        while (!reader.EndOfStream)
        {
            lineNumber++;
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = line.Split(',');
            if (fields.Length <= Math.Max(startDateIndex, endDateIndex)) continue;

            var startDateStr = fields[startDateIndex];
            var endDateStr = fields[endDateIndex];

            if (TryParseGtfsDate(startDateStr, out var startDate) &&
                TryParseGtfsDate(endDateStr, out var endDate))
            {
                if (startDate > endDate)
                {
                    report.Errors.Add(CreateIssue(
                        IssueSeverity.High,
                        "Calendar",
                        $"start_date ({startDateStr}) is after end_date ({endDateStr})",
                        calendarFile,
                        lineNumber));
                }

                // Check for unrealistic date ranges
                var span = endDate - startDate;
                if (span.TotalDays > 365 * 2)
                {
                    report.Warnings.Add(CreateIssue(
                        IssueSeverity.Low,
                        "Calendar",
                        $"Service period spans {span.TotalDays:F0} days (> 2 years) - verify if correct",
                        calendarFile,
                        lineNumber));
                }
            }
        }

        report.InfoMessages.Add($"Validated {lineNumber} calendar entries");
    }

    private async Task ValidateAgencyAsync(string extractPath, DataQualityReport report, CancellationToken cancellationToken)
    {
        var agencyFile = Path.Combine(extractPath, "agency.txt");
        if (!File.Exists(agencyFile)) return;

        var lineNumber = 0;

        using var reader = new StreamReader(agencyFile);
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(headerLine)) return;

        var headers = headerLine.Split(',');
        var agencyUrlIndex = Array.IndexOf(headers, "agency_url");
        var agencyTimezoneIndex = Array.IndexOf(headers, "agency_timezone");

        while (!reader.EndOfStream)
        {
            lineNumber++;
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = line.Split(',');

            // Validate URL
            if (agencyUrlIndex >= 0 && fields.Length > agencyUrlIndex)
            {
                var url = fields[agencyUrlIndex];
                if (!string.IsNullOrWhiteSpace(url) && !Uri.TryCreate(url, UriKind.Absolute, out _))
                {
                    report.Warnings.Add(CreateIssue(
                        IssueSeverity.Low,
                        "Agency",
                        $"Invalid agency_url format: {url}",
                        agencyFile,
                        lineNumber));
                }
            }

            // Validate timezone
            if (agencyTimezoneIndex >= 0 && fields.Length > agencyTimezoneIndex)
            {
                var timezone = fields[agencyTimezoneIndex];
                try
                {
                    TimeZoneInfo.FindSystemTimeZoneById(timezone);
                }
                catch
                {
                    report.Warnings.Add(CreateIssue(
                        IssueSeverity.Medium,
                        "Agency",
                        $"Unknown or invalid timezone: {timezone}",
                        agencyFile,
                        lineNumber));
                }
            }
        }

        report.InfoMessages.Add($"Validated {lineNumber} agencies");
    }

    private bool IsInFrance(double lat, double lon)
    {
        return lat >= FRANCE_MIN_LAT && lat <= FRANCE_MAX_LAT &&
               lon >= FRANCE_MIN_LON && lon <= FRANCE_MAX_LON;
    }

    private bool IsInDomTom(double lat, double lon)
    {
        foreach (var region in DomTomRegions.Values)
        {
            if (lat >= region.minLat && lat <= region.maxLat &&
                lon >= region.minLon && lon <= region.maxLon)
            {
                return true;
            }
        }
        return false;
    }

    private bool TryParseGtfsTime(string timeStr, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        if (string.IsNullOrWhiteSpace(timeStr)) return false;

        var parts = timeStr.Split(':');
        if (parts.Length != 3) return false;

        if (!int.TryParse(parts[0], out var hours) ||
            !int.TryParse(parts[1], out var minutes) ||
            !int.TryParse(parts[2], out var seconds))
        {
            return false;
        }

        // GTFS allows hours >= 24 for times after midnight
        if (minutes < 0 || minutes > 59 || seconds < 0 || seconds > 59)
        {
            return false;
        }

        time = new TimeSpan(hours, minutes, seconds);
        return true;
    }

    private bool TryParseGtfsDate(string dateStr, out DateTime date)
    {
        return DateTime.TryParseExact(dateStr, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private int CalculateQualityScore(DataQualityReport report)
    {
        var score = 100;

        // Deduct points for issues
        foreach (var error in report.Errors)
        {
            score -= error.Severity switch
            {
                IssueSeverity.Critical => 25,
                IssueSeverity.High => 10,
                IssueSeverity.Medium => 5,
                IssueSeverity.Low => 2,
                _ => 1
            };
        }

        foreach (var warning in report.Warnings)
        {
            score -= warning.Severity switch
            {
                IssueSeverity.Medium => 2,
                IssueSeverity.Low => 1,
                _ => 0
            };
        }

        return Math.Max(0, Math.Min(100, score));
    }

    private DataQualityIssue CreateIssue(IssueSeverity severity, string category, string message, string filePath, int lineNumber)
    {
        return new DataQualityIssue
        {
            Severity = severity,
            Category = category,
            Message = message,
            FilePath = filePath,
            LineNumber = lineNumber
        };
    }
}
