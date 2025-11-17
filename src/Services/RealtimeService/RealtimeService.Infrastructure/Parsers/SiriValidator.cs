using Microsoft.Extensions.Logging;
using RealtimeService.Domain.Entities;

namespace RealtimeService.Infrastructure.Parsers;

/// <summary>
/// Production-ready SIRI validator with anomaly detection
/// Validates SIRI data for consistency, plausibility, and correctness
/// </summary>
public sealed class SiriValidator
{
    private readonly ILogger<SiriValidator> _logger;
    private readonly List<ValidationIssue> _issues = new();

    // Validation thresholds
    private const double MaxSpeed = 150.0; // km/h for metros/trams
    private const double MaxDelay = 21600; // 6 hours in seconds
    private const double MaxLatitude = 90.0;
    private const double MinLatitude = -90.0;
    private const double MaxLongitude = 180.0;
    private const double MinLongitude = -180.0;

    // France geographic bounds (for basic sanity check)
    private const double FranceMinLat = 41.0;
    private const double FranceMaxLat = 51.5;
    private const double FranceMinLon = -5.5;
    private const double FranceMaxLon = 10.0;

    public SiriValidator(ILogger<SiriValidator> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Validates parsed SIRI realtime data
    /// </summary>
    public SiriValidationResult Validate(ParsedRealtimeData data, ValidationOptions? options = null)
    {
        _issues.Clear();
        options ??= new ValidationOptions();

        var startTime = DateTime.UtcNow;

        try
        {
            // Validate timestamp
            ValidateTimestamp(data);

            // Validate trip updates
            foreach (var tripUpdate in data.TripUpdates)
            {
                ValidateTripUpdate(tripUpdate, options);
            }

            // Validate vehicle positions
            foreach (var position in data.VehiclePositions)
            {
                ValidateVehiclePosition(position, options);
            }

            // Validate alerts
            foreach (var alert in data.Alerts)
            {
                ValidateAlert(alert, options);
            }

            // Cross-validate data consistency
            ValidateDataConsistency(data, options);

            var duration = DateTime.UtcNow - startTime;
            var errorCount = _issues.Count(i => i.Severity == IssueSeverity.Error);
            var warningCount = _issues.Count(i => i.Severity == IssueSeverity.Warning);

            _logger.LogInformation(
                "SIRI validation completed in {Duration}ms: {ErrorCount} errors, {WarningCount} warnings",
                duration.TotalMilliseconds, errorCount, warningCount);

            return new SiriValidationResult
            {
                IsValid = errorCount == 0,
                Issues = _issues.ToList(),
                Duration = duration,
                TripUpdatesValidated = data.TripUpdates.Count,
                VehiclePositionsValidated = data.VehiclePositions.Count,
                AlertsValidated = data.Alerts.Count
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during SIRI validation");
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Error,
                Category = "VALIDATION_ERROR",
                Message = $"Validation exception: {ex.Message}"
            });

            return new SiriValidationResult
            {
                IsValid = false,
                Issues = _issues.ToList(),
                Duration = DateTime.UtcNow - startTime
            };
        }
    }

    private void ValidateTimestamp(ParsedRealtimeData data)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var age = now - (long)data.Timestamp;

        if (age < -300) // More than 5 minutes in the future
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "TIMESTAMP_FUTURE",
                Message = $"Data timestamp is {-age} seconds in the future"
            });
        }
        else if (age > 600) // More than 10 minutes old
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "TIMESTAMP_OLD",
                Message = $"Data timestamp is {age} seconds old"
            });
        }
    }

    private void ValidateTripUpdate(TripUpdate tripUpdate, ValidationOptions options)
    {
        // Validate required fields
        if (string.IsNullOrEmpty(tripUpdate.TripId))
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Error,
                Category = "TRIP_MISSING_ID",
                Message = "TripUpdate is missing TripId",
                EntityId = tripUpdate.Id
            });
        }

        if (string.IsNullOrEmpty(tripUpdate.RouteId))
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "TRIP_MISSING_ROUTE",
                Message = $"TripUpdate {tripUpdate.TripId} is missing RouteId",
                EntityId = tripUpdate.Id
            });
        }

        // Validate timestamp
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var age = now - tripUpdate.Timestamp;

        if (age < -300 || age > 600)
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "TRIP_TIMESTAMP_ANOMALY",
                Message = $"TripUpdate {tripUpdate.TripId} has unusual timestamp age: {age} seconds",
                EntityId = tripUpdate.Id
            });
        }

        // Validate stop time updates
        if (!tripUpdate.StopTimeUpdates.Any())
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "TRIP_NO_STOPS",
                Message = $"TripUpdate {tripUpdate.TripId} has no stop time updates",
                EntityId = tripUpdate.Id
            });
        }

        foreach (var stopUpdate in tripUpdate.StopTimeUpdates)
        {
            ValidateStopTimeUpdate(stopUpdate, tripUpdate.TripId, options);
        }

        // Validate stop sequence is monotonic
        var sequences = tripUpdate.StopTimeUpdates.Select(s => s.StopSequence).ToList();
        if (sequences.Count > 1)
        {
            for (int i = 1; i < sequences.Count; i++)
            {
                if (sequences[i] <= sequences[i - 1])
                {
                    _issues.Add(new ValidationIssue
                    {
                        Severity = IssueSeverity.Warning,
                        Category = "TRIP_SEQUENCE_NOT_MONOTONIC",
                        Message = $"TripUpdate {tripUpdate.TripId} has non-monotonic stop sequences",
                        EntityId = tripUpdate.Id
                    });
                    break;
                }
            }
        }
    }

    private void ValidateStopTimeUpdate(StopTimeUpdate stopUpdate, string tripId, ValidationOptions options)
    {
        if (string.IsNullOrEmpty(stopUpdate.StopId))
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Error,
                Category = "STOP_MISSING_ID",
                Message = $"StopTimeUpdate in trip {tripId} is missing StopId",
                EntityId = stopUpdate.Id
            });
        }

        // Validate delays
        if (stopUpdate.Arrival?.Delay != null)
        {
            var delay = Math.Abs(stopUpdate.Arrival.Delay.Value);
            if (delay > MaxDelay)
            {
                _issues.Add(new ValidationIssue
                {
                    Severity = IssueSeverity.Error,
                    Category = "DELAY_EXCESSIVE",
                    Message = $"Stop {stopUpdate.StopId} has excessive arrival delay: {delay} seconds (> {MaxDelay})",
                    EntityId = stopUpdate.Id,
                    Details = $"TripId: {tripId}, StopSequence: {stopUpdate.StopSequence}"
                });
            }
            else if (delay > 3600 && options.WarnOnLargeDelays)
            {
                _issues.Add(new ValidationIssue
                {
                    Severity = IssueSeverity.Warning,
                    Category = "DELAY_LARGE",
                    Message = $"Stop {stopUpdate.StopId} has large arrival delay: {delay} seconds",
                    EntityId = stopUpdate.Id,
                    Details = $"TripId: {tripId}"
                });
            }
        }

        if (stopUpdate.Departure?.Delay != null)
        {
            var delay = Math.Abs(stopUpdate.Departure.Delay.Value);
            if (delay > MaxDelay)
            {
                _issues.Add(new ValidationIssue
                {
                    Severity = IssueSeverity.Error,
                    Category = "DELAY_EXCESSIVE",
                    Message = $"Stop {stopUpdate.StopId} has excessive departure delay: {delay} seconds (> {MaxDelay})",
                    EntityId = stopUpdate.Id,
                    Details = $"TripId: {tripId}, StopSequence: {stopUpdate.StopSequence}"
                });
            }
        }

        // Validate that departure is after arrival
        if (stopUpdate.Arrival?.Time != null && stopUpdate.Departure?.Time != null)
        {
            if (stopUpdate.Departure.Time < stopUpdate.Arrival.Time)
            {
                _issues.Add(new ValidationIssue
                {
                    Severity = IssueSeverity.Error,
                    Category = "TIME_ORDER_VIOLATION",
                    Message = $"Stop {stopUpdate.StopId} has departure before arrival",
                    EntityId = stopUpdate.Id,
                    Details = $"TripId: {tripId}"
                });
            }
        }
    }

    private void ValidateVehiclePosition(VehiclePosition position, ValidationOptions options)
    {
        if (string.IsNullOrEmpty(position.VehicleId))
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Error,
                Category = "VEHICLE_MISSING_ID",
                Message = "VehiclePosition is missing VehicleId",
                EntityId = position.Id
            });
        }

        // Validate coordinates
        if (position.Position != null)
        {
            var lat = position.Position.Latitude;
            var lon = position.Position.Longitude;

            if (lat < MinLatitude || lat > MaxLatitude)
            {
                _issues.Add(new ValidationIssue
                {
                    Severity = IssueSeverity.Error,
                    Category = "POSITION_INVALID_LATITUDE",
                    Message = $"Vehicle {position.VehicleId} has invalid latitude: {lat}",
                    EntityId = position.Id
                });
            }

            if (lon < MinLongitude || lon > MaxLongitude)
            {
                _issues.Add(new ValidationIssue
                {
                    Severity = IssueSeverity.Error,
                    Category = "POSITION_INVALID_LONGITUDE",
                    Message = $"Vehicle {position.VehicleId} has invalid longitude: {lon}",
                    EntityId = position.Id
                });
            }

            // Check if in expected geographic region (France by default)
            if (options.ValidateGeographicBounds)
            {
                if (lat < FranceMinLat || lat > FranceMaxLat || lon < FranceMinLon || lon > FranceMaxLon)
                {
                    _issues.Add(new ValidationIssue
                    {
                        Severity = IssueSeverity.Warning,
                        Category = "POSITION_OUT_OF_BOUNDS",
                        Message = $"Vehicle {position.VehicleId} position ({lat}, {lon}) is outside expected bounds",
                        EntityId = position.Id
                    });
                }
            }

            // Validate bearing
            if (position.Position.Bearing.HasValue)
            {
                var bearing = position.Position.Bearing.Value;
                if (bearing < 0 || bearing > 360)
                {
                    _issues.Add(new ValidationIssue
                    {
                        Severity = IssueSeverity.Warning,
                        Category = "POSITION_INVALID_BEARING",
                        Message = $"Vehicle {position.VehicleId} has invalid bearing: {bearing} (must be 0-360)",
                        EntityId = position.Id
                    });
                }
            }

            // Validate speed
            if (position.Position.Speed.HasValue)
            {
                var speedMs = position.Position.Speed.Value;
                var speedKmh = speedMs * 3.6;

                if (speedKmh < 0)
                {
                    _issues.Add(new ValidationIssue
                    {
                        Severity = IssueSeverity.Error,
                        Category = "SPEED_NEGATIVE",
                        Message = $"Vehicle {position.VehicleId} has negative speed: {speedKmh} km/h",
                        EntityId = position.Id
                    });
                }
                else if (speedKmh > MaxSpeed)
                {
                    _issues.Add(new ValidationIssue
                    {
                        Severity = IssueSeverity.Warning,
                        Category = "SPEED_EXCESSIVE",
                        Message = $"Vehicle {position.VehicleId} has excessive speed: {speedKmh:F1} km/h (> {MaxSpeed})",
                        EntityId = position.Id
                    });
                }
            }
        }
        else
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "VEHICLE_NO_POSITION",
                Message = $"Vehicle {position.VehicleId} has no position data",
                EntityId = position.Id
            });
        }
    }

    private void ValidateAlert(Alert alert, ValidationOptions options)
    {
        if (string.IsNullOrEmpty(alert.ExternalId))
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "ALERT_NO_ID",
                Message = "Alert has no external ID",
                EntityId = alert.Id
            });
        }

        if (!alert.HeaderText.Any() && !alert.DescriptionText.Any())
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "ALERT_NO_TEXT",
                Message = $"Alert {alert.ExternalId} has no header or description text",
                EntityId = alert.Id
            });
        }

        // Validate active periods
        foreach (var period in alert.ActivePeriods)
        {
            if (period.Start.HasValue && period.End.HasValue)
            {
                if (period.End.Value < period.Start.Value)
                {
                    _issues.Add(new ValidationIssue
                    {
                        Severity = IssueSeverity.Error,
                        Category = "ALERT_INVALID_PERIOD",
                        Message = $"Alert {alert.ExternalId} has end time before start time",
                        EntityId = alert.Id
                    });
                }
            }
        }
    }

    private void ValidateDataConsistency(ParsedRealtimeData data, ValidationOptions options)
    {
        // Check for duplicate vehicle IDs
        var vehicleIds = data.VehiclePositions
            .Where(v => !string.IsNullOrEmpty(v.VehicleId))
            .GroupBy(v => v.VehicleId)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        foreach (var vehicleId in vehicleIds)
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Category = "DUPLICATE_VEHICLE",
                Message = $"Duplicate vehicle position entries for vehicle: {vehicleId}"
            });
        }

        // Check for trips without vehicles
        if (options.ValidateTripVehicleConsistency)
        {
            var vehicleIdsSet = new HashSet<string>(
                data.VehiclePositions.Where(v => !string.IsNullOrEmpty(v.VehicleId)).Select(v => v.VehicleId!));

            var tripsWithVehicles = data.TripUpdates
                .Where(t => !string.IsNullOrEmpty(t.VehicleId))
                .ToList();

            foreach (var trip in tripsWithVehicles)
            {
                if (!vehicleIdsSet.Contains(trip.VehicleId!))
                {
                    _issues.Add(new ValidationIssue
                    {
                        Severity = IssueSeverity.Info,
                        Category = "TRIP_VEHICLE_NOT_FOUND",
                        Message = $"Trip {trip.TripId} references vehicle {trip.VehicleId} but no position data found",
                        EntityId = trip.Id
                    });
                }
            }
        }
    }
}

/// <summary>
/// SIRI validation result
/// </summary>
public class SiriValidationResult
{
    public bool IsValid { get; set; }
    public List<ValidationIssue> Issues { get; set; } = new();
    public TimeSpan Duration { get; set; }
    public int TripUpdatesValidated { get; set; }
    public int VehiclePositionsValidated { get; set; }
    public int AlertsValidated { get; set; }

    public int ErrorCount => Issues.Count(i => i.Severity == IssueSeverity.Error);
    public int WarningCount => Issues.Count(i => i.Severity == IssueSeverity.Warning);
    public int InfoCount => Issues.Count(i => i.Severity == IssueSeverity.Info);
}

/// <summary>
/// Individual validation issue
/// </summary>
public class ValidationIssue
{
    public IssueSeverity Severity { get; set; }
    public string Category { get; set; } = "";
    public string Message { get; set; } = "";
    public string? EntityId { get; set; }
    public string? Details { get; set; }
}

/// <summary>
/// Issue severity
/// </summary>
public enum IssueSeverity
{
    Info,
    Warning,
    Error
}

/// <summary>
/// Validation options
/// </summary>
public class ValidationOptions
{
    public bool WarnOnLargeDelays { get; set; } = true;
    public bool ValidateGeographicBounds { get; set; } = true;
    public bool ValidateTripVehicleConsistency { get; set; } = false;
}
