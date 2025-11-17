using Google.Protobuf;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using RealtimeService.Domain.Services;
using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;
using TransitRealtime;

namespace RealtimeService.Infrastructure.Clients;

/// <summary>
/// Complete implementation of PRIM IDFM API client (Île-de-France Mobilités)
/// Supports both GTFS-RT and SIRI protocols
/// </summary>
public sealed class PrimIdfmClient : IPrimIdfmClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<PrimIdfmClient> _logger;
    private readonly PrimIdfmOptions _options;
    private readonly IAsyncPolicy<HttpResponseMessage> _resiliencePolicy;

    private const string BaseUrl = "https://prim.iledefrance-mobilites.fr/marketplace";
    private const string GtfsRtVehiclePositionsUrl = "/general-message-gtfs-rt";
    private const string GtfsRtTripUpdatesUrl = "/estimated-timetable-gtfs-rt";
    private const string GtfsRtAlertsUrl = "/general-message-gtfs-rt";
    private const string SiriBaseUrl = "/stop-monitoring";

    public string DataSourceName => "PRIM IDFM";

    public PrimIdfmClient(
        IHttpClientFactory httpClientFactory,
        ILogger<PrimIdfmClient> logger,
        IOptions<PrimIdfmOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _options = options.Value;

        // Configure resilience policy
        var retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode && (int)r.StatusCode >= 500)
            .Or<HttpRequestException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "PRIM IDFM request failed (attempt {Attempt}/3). Status: {Status}",
                        retryCount, outcome.Result?.StatusCode);
                });

        var circuitBreakerPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30),
                onBreak: (outcome, duration) =>
                {
                    _logger.LogError("PRIM IDFM circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("PRIM IDFM circuit breaker reset");
                });

        _resiliencePolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
    }

    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var response = await client.HeadAsync(
                $"{BaseUrl}{GtfsRtVehiclePositionsUrl}",
                cancellationToken);

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PRIM IDFM health check failed");
            return false;
        }
    }

    public async Task<IReadOnlyList<VehiclePositionInfo>> GetVehiclePositionsAsync(
        string? lineId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching vehicle positions from PRIM IDFM (lineId: {LineId})", lineId ?? "all");

        try
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var url = $"{BaseUrl}{GtfsRtVehiclePositionsUrl}";
            if (!string.IsNullOrWhiteSpace(lineId))
            {
                url += $"?LineRef={Uri.EscapeDataString(lineId)}";
            }

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var gtfsRtData = await response.Content.ReadAsByteArrayAsync(cancellationToken);

            // Parse GTFS-RT protobuf
            var feed = FeedMessage.Parser.ParseFrom(gtfsRtData);

            var positions = ParseVehiclePositions(feed);

            _logger.LogInformation("Fetched {Count} vehicle positions", positions.Count);

            return positions;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching vehicle positions");
            throw;
        }
    }

    public async Task<IReadOnlyList<TripUpdateInfo>> GetTripUpdatesAsync(
        string? lineId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching trip updates from PRIM IDFM (lineId: {LineId})", lineId ?? "all");

        try
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var url = $"{BaseUrl}{GtfsRtTripUpdatesUrl}";
            if (!string.IsNullOrWhiteSpace(lineId))
            {
                url += $"?LineRef={Uri.EscapeDataString(lineId)}";
            }

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var gtfsRtData = await response.Content.ReadAsByteArrayAsync(cancellationToken);

            // Parse GTFS-RT protobuf
            var feed = FeedMessage.Parser.ParseFrom(gtfsRtData);

            var updates = ParseTripUpdates(feed);

            _logger.LogInformation("Fetched {Count} trip updates", updates.Count);

            return updates;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching trip updates");
            throw;
        }
    }

    public async Task<IReadOnlyList<ServiceAlertInfo>> GetServiceAlertsAsync(
        string? lineId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching service alerts from PRIM IDFM (lineId: {LineId})", lineId ?? "all");

        try
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var url = $"{BaseUrl}{GtfsRtAlertsUrl}";
            if (!string.IsNullOrWhiteSpace(lineId))
            {
                url += $"?LineRef={Uri.EscapeDataString(lineId)}";
            }

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var gtfsRtData = await response.Content.ReadAsByteArrayAsync(cancellationToken);

            // Parse GTFS-RT protobuf
            var feed = FeedMessage.Parser.ParseFrom(gtfsRtData);

            var alerts = ParseServiceAlerts(feed);

            _logger.LogInformation("Fetched {Count} service alerts", alerts.Count);

            return alerts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching service alerts");
            throw;
        }
    }

    public async Task<SiriResponse> GetSiriStopMonitoringAsync(
        string stopId,
        int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching SIRI stop monitoring for stop {StopId}", stopId);

        try
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var url = $"{BaseUrl}{SiriBaseUrl}?" +
                      $"MonitoringRef={Uri.EscapeDataString(stopId)}&" +
                      $"MaximumStopVisits={maxResults}";

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var xmlContent = await response.Content.ReadAsStringAsync(cancellationToken);

            var siriResponse = ParseSiriStopMonitoring(xmlContent, stopId);

            _logger.LogInformation("Fetched {Count} monitored calls for stop {StopId}",
                siriResponse.MonitoredCalls.Count, stopId);

            return siriResponse;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching SIRI stop monitoring for stop {StopId}", stopId);
            throw;
        }
    }

    private void AddAuthenticationHeaders(HttpClient client)
    {
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            client.DefaultRequestHeaders.Add("apikey", _options.ApiKey);
        }
    }

    private IReadOnlyList<VehiclePositionInfo> ParseVehiclePositions(FeedMessage feed)
    {
        var positions = new List<VehiclePositionInfo>();

        try
        {
            foreach (var entity in feed.Entity)
            {
                if (!entity.HasVehicle)
                {
                    continue;
                }

                var vehicle = entity.Vehicle;

                if (!vehicle.HasPosition || !vehicle.HasTrip)
                {
                    continue;
                }

                var timestamp = DateTimeOffset.FromUnixTimeSeconds(vehicle.Timestamp).UtcDateTime;

                positions.Add(new VehiclePositionInfo
                {
                    VehicleId = vehicle.Vehicle?.Id ?? entity.Id,
                    TripId = vehicle.Trip.TripId,
                    RouteId = vehicle.Trip.RouteId,
                    Latitude = vehicle.Position.Latitude,
                    Longitude = vehicle.Position.Longitude,
                    Bearing = vehicle.Position.HasBearing ? vehicle.Position.Bearing : null,
                    Speed = vehicle.Position.HasSpeed ? vehicle.Position.Speed : null,
                    Timestamp = timestamp,
                    CurrentStopId = vehicle.HasStopId ? vehicle.StopId : null,
                    CurrentStatus = vehicle.HasCurrentStatus ? vehicle.CurrentStatus.ToString() : null
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing vehicle positions");
        }

        return positions;
    }

    private IReadOnlyList<TripUpdateInfo> ParseTripUpdates(FeedMessage feed)
    {
        var updates = new List<TripUpdateInfo>();

        try
        {
            foreach (var entity in feed.Entity)
            {
                if (!entity.HasTripUpdate)
                {
                    continue;
                }

                var tripUpdate = entity.TripUpdate;

                if (!tripUpdate.HasTrip)
                {
                    continue;
                }

                var timestamp = DateTimeOffset.FromUnixTimeSeconds(tripUpdate.Timestamp).UtcDateTime;

                var stopTimeUpdates = new List<StopTimeUpdateInfo>();

                foreach (var stopTimeUpdate in tripUpdate.StopTimeUpdate)
                {
                    DateTime? scheduledArrival = null;
                    DateTime? expectedArrival = null;
                    int? arrivalDelay = null;

                    if (stopTimeUpdate.HasArrival)
                    {
                        if (stopTimeUpdate.Arrival.HasTime)
                        {
                            expectedArrival = DateTimeOffset.FromUnixTimeSeconds(stopTimeUpdate.Arrival.Time).UtcDateTime;
                        }
                        if (stopTimeUpdate.Arrival.HasDelay)
                        {
                            arrivalDelay = stopTimeUpdate.Arrival.Delay;
                        }
                    }

                    DateTime? scheduledDeparture = null;
                    DateTime? expectedDeparture = null;
                    int? departureDelay = null;

                    if (stopTimeUpdate.HasDeparture)
                    {
                        if (stopTimeUpdate.Departure.HasTime)
                        {
                            expectedDeparture = DateTimeOffset.FromUnixTimeSeconds(stopTimeUpdate.Departure.Time).UtcDateTime;
                        }
                        if (stopTimeUpdate.Departure.HasDelay)
                        {
                            departureDelay = stopTimeUpdate.Departure.Delay;
                        }
                    }

                    stopTimeUpdates.Add(new StopTimeUpdateInfo
                    {
                        StopId = stopTimeUpdate.StopId,
                        StopSequence = (int)stopTimeUpdate.StopSequence,
                        ScheduledArrival = scheduledArrival,
                        ExpectedArrival = expectedArrival,
                        ScheduledDeparture = scheduledDeparture,
                        ExpectedDeparture = expectedDeparture,
                        ArrivalDelay = arrivalDelay,
                        DepartureDelay = departureDelay
                    });
                }

                updates.Add(new TripUpdateInfo
                {
                    TripId = tripUpdate.Trip.TripId,
                    RouteId = tripUpdate.Trip.RouteId,
                    Timestamp = timestamp,
                    StopTimeUpdates = stopTimeUpdates
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing trip updates");
        }

        return updates;
    }

    private IReadOnlyList<ServiceAlertInfo> ParseServiceAlerts(FeedMessage feed)
    {
        var alerts = new List<ServiceAlertInfo>();

        try
        {
            foreach (var entity in feed.Entity)
            {
                if (!entity.HasAlert)
                {
                    continue;
                }

                var alert = entity.Alert;

                var headerText = alert.HeaderText?.Translation.FirstOrDefault()?.Text ?? "";
                var descriptionText = alert.DescriptionText?.Translation.FirstOrDefault()?.Text ?? "";

                DateTime? startTime = null;
                DateTime? endTime = null;

                if (alert.ActivePeriod.Count > 0)
                {
                    var period = alert.ActivePeriod[0];
                    if (period.HasStart)
                    {
                        startTime = DateTimeOffset.FromUnixTimeSeconds((long)period.Start).UtcDateTime;
                    }
                    if (period.HasEnd)
                    {
                        endTime = DateTimeOffset.FromUnixTimeSeconds((long)period.End).UtcDateTime;
                    }
                }

                var affectedRoutes = new List<string>();
                var affectedStops = new List<string>();

                foreach (var informedEntity in alert.InformedEntity)
                {
                    if (!string.IsNullOrWhiteSpace(informedEntity.RouteId))
                    {
                        affectedRoutes.Add(informedEntity.RouteId);
                    }
                    if (!string.IsNullOrWhiteSpace(informedEntity.StopId))
                    {
                        affectedStops.Add(informedEntity.StopId);
                    }
                }

                var severity = alert.HasSeverityLevel
                    ? alert.SeverityLevel.ToString()
                    : null;

                alerts.Add(new ServiceAlertInfo
                {
                    Id = entity.Id,
                    HeaderText = headerText,
                    DescriptionText = descriptionText,
                    Severity = severity,
                    StartTime = startTime,
                    EndTime = endTime,
                    AffectedRoutes = affectedRoutes,
                    AffectedStops = affectedStops
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing service alerts");
        }

        return alerts;
    }

    private SiriResponse ParseSiriStopMonitoring(string xmlContent, string stopId)
    {
        var monitoredCalls = new List<SiriMonitoredCall>();

        try
        {
            var doc = XDocument.Parse(xmlContent);
            XNamespace ns = "http://www.siri.org.uk/siri";

            var stopName = doc.Descendants(ns + "StopName").FirstOrDefault()?.Value ?? stopId;

            var monitoredStopVisits = doc.Descendants(ns + "MonitoredStopVisit");

            foreach (var visit in monitoredStopVisits)
            {
                var monitoredVehicleJourney = visit.Element(ns + "MonitoredVehicleJourney");
                if (monitoredVehicleJourney == null)
                {
                    continue;
                }

                var lineRef = monitoredVehicleJourney.Element(ns + "LineRef")?.Value ?? "";
                var directionRef = monitoredVehicleJourney.Element(ns + "DirectionRef")?.Value ?? "";
                var destinationName = monitoredVehicleJourney.Element(ns + "DestinationName")?.Value ?? "";
                var vehicleRef = monitoredVehicleJourney.Element(ns + "VehicleRef")?.Value ?? "";

                var monitoredCall = monitoredVehicleJourney.Element(ns + "MonitoredCall");
                if (monitoredCall == null)
                {
                    continue;
                }

                DateTime? aimedArrival = null;
                DateTime? expectedArrival = null;
                DateTime? aimedDeparture = null;
                DateTime? expectedDeparture = null;

                if (DateTime.TryParse(monitoredCall.Element(ns + "AimedArrivalTime")?.Value, out var aimArr))
                {
                    aimedArrival = aimArr;
                }
                if (DateTime.TryParse(monitoredCall.Element(ns + "ExpectedArrivalTime")?.Value, out var expArr))
                {
                    expectedArrival = expArr;
                }
                if (DateTime.TryParse(monitoredCall.Element(ns + "AimedDepartureTime")?.Value, out var aimDep))
                {
                    aimedDeparture = aimDep;
                }
                if (DateTime.TryParse(monitoredCall.Element(ns + "ExpectedDepartureTime")?.Value, out var expDep))
                {
                    expectedDeparture = expDep;
                }

                int? proximityMinutes = null;
                if (aimedArrival.HasValue && expectedArrival.HasValue)
                {
                    proximityMinutes = (int)(expectedArrival.Value - DateTime.UtcNow).TotalMinutes;
                }

                var departureStatus = "onTime";
                if (aimedDeparture.HasValue && expectedDeparture.HasValue)
                {
                    var delay = (expectedDeparture.Value - aimedDeparture.Value).TotalMinutes;
                    if (delay > 2)
                    {
                        departureStatus = "delayed";
                    }
                    else if (delay < -2)
                    {
                        departureStatus = "early";
                    }
                }

                monitoredCalls.Add(new SiriMonitoredCall
                {
                    LineRef = lineRef,
                    DirectionRef = directionRef,
                    DestinationName = destinationName,
                    VehicleRef = vehicleRef,
                    AimedArrivalTime = aimedArrival,
                    ExpectedArrivalTime = expectedArrival,
                    AimedDepartureTime = aimedDeparture,
                    ExpectedDepartureTime = expectedDeparture,
                    ArrivalProximityText = proximityMinutes,
                    DepartureStatus = departureStatus
                });
            }

            return new SiriResponse
            {
                StopId = stopId,
                StopName = stopName,
                ResponseTimestamp = DateTime.UtcNow,
                MonitoredCalls = monitoredCalls
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing SIRI stop monitoring");

            return new SiriResponse
            {
                StopId = stopId,
                StopName = stopId,
                ResponseTimestamp = DateTime.UtcNow,
                MonitoredCalls = Array.Empty<SiriMonitoredCall>()
            };
        }
    }
}

public class PrimIdfmOptions
{
    public string? ApiKey { get; set; }
}
