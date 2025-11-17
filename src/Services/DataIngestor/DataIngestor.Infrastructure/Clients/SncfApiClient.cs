using DataIngestor.Domain.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace DataIngestor.Infrastructure.Clients;

/// <summary>
/// Complete implementation of SNCF API client (Transilien, TER, Gares & Connexions)
/// </summary>
public sealed class SncfApiClient : ISncfApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<SncfApiClient> _logger;
    private readonly SncfApiOptions _options;
    private readonly IAsyncPolicy<HttpResponseMessage> _resiliencePolicy;
    private string? _accessToken;
    private DateTime _tokenExpiration = DateTime.MinValue;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private const string TransilienBaseUrl = "https://api.transilien.com";
    private const string SncfApiBaseUrl = "https://api.sncf.com/v1";
    private const string GaresConnexionsUrl = "https://ressources.data.sncf.com/api/v2";

    public string DataSourceName => "SNCF APIs";

    public SncfApiClient(
        IHttpClientFactory httpClientFactory,
        ILogger<SncfApiClient> logger,
        IOptions<SncfApiOptions> options)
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
                        "SNCF API request failed (attempt {Attempt}/3). Status: {Status}",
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
                    _logger.LogError("SNCF API circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("SNCF API circuit breaker reset");
                });

        _resiliencePolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
    }

    public async Task<DataSourceHealthStatus> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var response = await client.GetAsync(
                $"{GaresConnexionsUrl}/catalog/datasets?rows=1",
                cancellationToken);

            sw.Stop();

            return new DataSourceHealthStatus
            {
                IsHealthy = response.IsSuccessStatusCode,
                Message = response.IsSuccessStatusCode
                    ? "SNCF APIs accessible"
                    : $"SNCF APIs returned status {response.StatusCode}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "SNCF health check failed");

            return new DataSourceHealthStatus
            {
                IsHealthy = false,
                Message = $"Health check failed: {ex.Message}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
    }

    public async Task<IReadOnlyList<Departure>> GetTransilienDeparturesAsync(
        string stationCode,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching Transilien departures for station {StationCode}", stationCode);

        try
        {
            await EnsureAuthenticatedAsync(cancellationToken);

            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var url = $"{TransilienBaseUrl}/gare/{stationCode}/depart";

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Station not found: {StationCode}", stationCode);
                return Array.Empty<Departure>();
            }

            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            // Parse XML response (Transilien API returns XML)
            var departures = ParseTransilienDepartures(content);

            _logger.LogInformation("Found {Count} departures for station {StationCode}",
                departures.Count, stationCode);

            return departures;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching Transilien departures for station {StationCode}", stationCode);
            throw;
        }
    }

    public async Task<IReadOnlyList<TrainSchedule>> GetTerSchedulesAsync(
        string originStationCode,
        string? destinationStationCode = null,
        DateTime? dateTime = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Fetching TER schedules: origin={Origin}, destination={Destination}, dateTime={DateTime}",
            originStationCode, destinationStationCode, dateTime);

        try
        {
            await EnsureAuthenticatedAsync(cancellationToken);

            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var queryParams = new List<string>
            {
                $"from={Uri.EscapeDataString(originStationCode)}"
            };

            if (!string.IsNullOrWhiteSpace(destinationStationCode))
            {
                queryParams.Add($"to={Uri.EscapeDataString(destinationStationCode)}");
            }

            if (dateTime.HasValue)
            {
                queryParams.Add($"datetime={dateTime.Value:yyyy-MM-ddTHH:mm:ss}");
            }

            var url = $"{SncfApiBaseUrl}/coverage/sncf/journeys?{string.Join("&", queryParams)}";

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);

            var schedules = ParseTerSchedules(jsonResponse);

            _logger.LogInformation("Found {Count} TER schedules", schedules.Count);

            return schedules;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching TER schedules");
            throw;
        }
    }

    public async Task<StationInfo?> GetStationInfoAsync(
        string stationCode,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching station info for {StationCode}", stationCode);

        try
        {
            var client = _httpClientFactory.CreateClient();

            // Use Gares & Connexions open data API
            var url = $"{GaresConnexionsUrl}/catalog/datasets/liste-des-gares/records?" +
                      $"where=code_uic='{stationCode}'&limit=1";

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Station not found: {StationCode}", stationCode);
                return null;
            }

            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);

            return ParseStationInfo(jsonResponse, stationCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching station info for {StationCode}", stationCode);
            throw;
        }
    }

    public async Task<IReadOnlyList<StationInfo>> SearchStationsAsync(
        string searchQuery,
        int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Searching stations: query={Query}, maxResults={MaxResults}",
            searchQuery, maxResults);

        try
        {
            var client = _httpClientFactory.CreateClient();

            var url = $"{GaresConnexionsUrl}/catalog/datasets/liste-des-gares/records?" +
                      $"q={Uri.EscapeDataString(searchQuery)}&limit={maxResults}";

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);

            var stations = ParseStationList(jsonResponse);

            _logger.LogInformation("Found {Count} stations matching '{Query}'",
                stations.Count, searchQuery);

            return stations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching stations");
            throw;
        }
    }

    public async Task<IReadOnlyList<SncfAlert>> GetAlertsAsync(
        string? lineCode = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching SNCF alerts (line: {LineCode})", lineCode ?? "all");

        try
        {
            await EnsureAuthenticatedAsync(cancellationToken);

            var client = _httpClientFactory.CreateClient();
            AddAuthenticationHeaders(client);

            var url = string.IsNullOrWhiteSpace(lineCode)
                ? $"{SncfApiBaseUrl}/coverage/sncf/traffic_reports"
                : $"{SncfApiBaseUrl}/coverage/sncf/lines/{Uri.EscapeDataString(lineCode)}/traffic_reports";

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);

            var alerts = ParseAlerts(jsonResponse);

            _logger.LogInformation("Found {Count} alerts", alerts.Count);

            return alerts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching alerts");
            throw;
        }
    }

    private async Task EnsureAuthenticatedAsync(CancellationToken cancellationToken)
    {
        // Skip if no OAuth is configured (using API key only)
        if (string.IsNullOrWhiteSpace(_options.ClientId))
        {
            return;
        }

        // Check if token is still valid
        if (!string.IsNullOrWhiteSpace(_accessToken) && DateTime.UtcNow < _tokenExpiration)
        {
            return;
        }

        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            // Double-check after acquiring lock
            if (!string.IsNullOrWhiteSpace(_accessToken) && DateTime.UtcNow < _tokenExpiration)
            {
                return;
            }

            _logger.LogInformation("Acquiring new OAuth token");

            var client = _httpClientFactory.CreateClient();

            var request = new HttpRequestMessage(HttpMethod.Post, _options.TokenEndpoint);
            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = _options.ClientId!,
                ["client_secret"] = _options.ClientSecret!,
                ["scope"] = _options.Scope ?? "read"
            });

            request.Content = content;

            var response = await client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);

            _accessToken = jsonResponse.GetProperty("access_token").GetString();
            var expiresIn = jsonResponse.GetProperty("expires_in").GetInt32();
            _tokenExpiration = DateTime.UtcNow.AddSeconds(expiresIn - 60); // Refresh 1 minute early

            _logger.LogInformation("OAuth token acquired, expires in {ExpiresIn}s", expiresIn);
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private void AddAuthenticationHeaders(HttpClient client)
    {
        if (!string.IsNullOrWhiteSpace(_accessToken))
        {
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _accessToken);
        }
        else if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            client.DefaultRequestHeaders.Add("Authorization", _options.ApiKey);
        }
    }

    private IReadOnlyList<Departure> ParseTransilienDepartures(string xmlContent)
    {
        var departures = new List<Departure>();

        try
        {
            var doc = XDocument.Parse(xmlContent);
            var trainElements = doc.Descendants("train");

            foreach (var train in trainElements)
            {
                var trainNumber = train.Element("num")?.Value ?? "";
                var mission = train.Element("miss")?.Value;
                var destination = train.Element("term")?.Value ?? "";
                var scheduledTime = train.Element("date")?.Value;
                var expectedTime = train.Element("etat")?.Value;
                var platform = train.Element("voie")?.Value ?? "";

                if (!DateTime.TryParse(scheduledTime, out var scheduledDeparture))
                {
                    continue;
                }

                DateTime? expected = null;
                if (DateTime.TryParse(expectedTime, out var expectedDeparture))
                {
                    expected = expectedDeparture;
                }

                TimeSpan? delay = null;
                if (expected.HasValue)
                {
                    delay = expected.Value - scheduledDeparture;
                }

                var state = delay.HasValue && delay.Value.TotalMinutes > 0
                    ? "Delayed"
                    : delay.HasValue && delay.Value.TotalMinutes < 0
                    ? "Early"
                    : "On time";

                departures.Add(new Departure
                {
                    TrainNumber = trainNumber,
                    LineCode = mission ?? "",
                    LineName = mission ?? "",
                    Destination = destination,
                    ScheduledDepartureTime = scheduledDeparture,
                    ExpectedDepartureTime = expected,
                    Delay = delay,
                    Platform = platform,
                    State = state,
                    Mission = mission
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Transilien departures XML");
        }

        return departures;
    }

    private IReadOnlyList<TrainSchedule> ParseTerSchedules(JsonElement json)
    {
        var schedules = new List<TrainSchedule>();

        try
        {
            if (!json.TryGetProperty("journeys", out var journeys))
            {
                return schedules;
            }

            foreach (var journey in journeys.EnumerateArray())
            {
                if (!journey.TryGetProperty("sections", out var sections))
                {
                    continue;
                }

                foreach (var section in sections.EnumerateArray())
                {
                    if (!section.TryGetProperty("type", out var type) ||
                        type.GetString() != "public_transport")
                    {
                        continue;
                    }

                    var trainNumber = section.TryGetProperty("display_informations", out var displayInfo) &&
                                     displayInfo.TryGetProperty("headsign", out var headsign)
                        ? headsign.GetString() ?? ""
                        : "";

                    var originStation = section.TryGetProperty("from", out var from) &&
                                       from.TryGetProperty("name", out var fromName)
                        ? fromName.GetString() ?? ""
                        : "";

                    var destinationStation = section.TryGetProperty("to", out var to) &&
                                           to.TryGetProperty("name", out var toName)
                        ? toName.GetString() ?? ""
                        : "";

                    var departureTimeStr = section.TryGetProperty("departure_date_time", out var depTime)
                        ? depTime.GetString()
                        : null;

                    var arrivalTimeStr = section.TryGetProperty("arrival_date_time", out var arrTime)
                        ? arrTime.GetString()
                        : null;

                    if (!DateTime.TryParse(departureTimeStr, out var departureTime) ||
                        !DateTime.TryParse(arrivalTimeStr, out var arrivalTime))
                    {
                        continue;
                    }

                    schedules.Add(new TrainSchedule
                    {
                        TrainNumber = trainNumber,
                        OriginStation = originStation,
                        DestinationStation = destinationStation,
                        DepartureTime = departureTime,
                        ArrivalTime = arrivalTime,
                        Stops = Array.Empty<TrainStop>(), // Could be parsed from stop_date_times
                        TrainType = "TER"
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing TER schedules JSON");
        }

        return schedules;
    }

    private StationInfo? ParseStationInfo(JsonElement json, string stationCode)
    {
        try
        {
            if (!json.TryGetProperty("records", out var records) ||
                records.GetArrayLength() == 0)
            {
                return null;
            }

            var record = records[0];
            if (!record.TryGetProperty("fields", out var fields))
            {
                return null;
            }

            var name = fields.TryGetProperty("libelle", out var libelle)
                ? libelle.GetString() ?? "Unknown"
                : "Unknown";

            double latitude = 0;
            double longitude = 0;

            if (fields.TryGetProperty("geo_point_2d", out var geoPoint))
            {
                if (geoPoint.TryGetProperty("lat", out var lat))
                {
                    latitude = lat.GetDouble();
                }
                if (geoPoint.TryGetProperty("lon", out var lon))
                {
                    longitude = lon.GetDouble();
                }
            }

            var services = new List<string>();
            if (fields.TryGetProperty("services", out var servicesField))
            {
                var servicesStr = servicesField.GetString();
                if (!string.IsNullOrWhiteSpace(servicesStr))
                {
                    services.AddRange(servicesStr.Split(',', StringSplitOptions.RemoveEmptyEntries));
                }
            }

            return new StationInfo
            {
                Code = stationCode,
                Name = name,
                Latitude = latitude,
                Longitude = longitude,
                Address = fields.TryGetProperty("adresse", out var addr) ? addr.GetString() : null,
                City = fields.TryGetProperty("commune", out var city) ? city.GetString() : null,
                ZipCode = fields.TryGetProperty("code_postal", out var zip) ? zip.GetString() : null,
                Services = services,
                HasParking = services.Any(s => s.Contains("parking", StringComparison.OrdinalIgnoreCase)),
                HasBikeParking = services.Any(s => s.Contains("vélo", StringComparison.OrdinalIgnoreCase) ||
                                                  s.Contains("bike", StringComparison.OrdinalIgnoreCase))
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing station info");
            return null;
        }
    }

    private IReadOnlyList<StationInfo> ParseStationList(JsonElement json)
    {
        var stations = new List<StationInfo>();

        try
        {
            if (!json.TryGetProperty("records", out var records))
            {
                return stations;
            }

            foreach (var record in records.EnumerateArray())
            {
                if (!record.TryGetProperty("fields", out var fields))
                {
                    continue;
                }

                var code = fields.TryGetProperty("code_uic", out var codeUic)
                    ? codeUic.GetString() ?? ""
                    : "";

                if (string.IsNullOrWhiteSpace(code))
                {
                    continue;
                }

                var stationInfo = ParseStationInfo(json, code);
                if (stationInfo != null)
                {
                    stations.Add(stationInfo);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing station list");
        }

        return stations;
    }

    private IReadOnlyList<SncfAlert> ParseAlerts(JsonElement json)
    {
        var alerts = new List<SncfAlert>();

        try
        {
            if (!json.TryGetProperty("traffic_reports", out var reports))
            {
                return alerts;
            }

            foreach (var report in reports.EnumerateArray())
            {
                var id = report.TryGetProperty("id", out var idProp)
                    ? idProp.GetString() ?? Guid.NewGuid().ToString()
                    : Guid.NewGuid().ToString();

                var title = report.TryGetProperty("title", out var titleProp)
                    ? titleProp.GetString() ?? ""
                    : "";

                var description = report.TryGetProperty("message", out var msgProp)
                    ? msgProp.GetString() ?? ""
                    : "";

                var severity = report.TryGetProperty("severity", out var sevProp) &&
                              sevProp.TryGetProperty("name", out var sevName)
                    ? sevName.GetString() ?? "Info"
                    : "Info";

                var affectedLines = new List<string>();
                if (report.TryGetProperty("lines", out var lines))
                {
                    foreach (var line in lines.EnumerateArray())
                    {
                        if (line.TryGetProperty("name", out var lineName))
                        {
                            var name = lineName.GetString();
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                affectedLines.Add(name);
                            }
                        }
                    }
                }

                alerts.Add(new SncfAlert
                {
                    Id = id,
                    Title = title,
                    Description = description,
                    Severity = severity,
                    StartDate = DateTime.UtcNow, // API doesn't always provide explicit dates
                    EndDate = null,
                    AffectedLines = affectedLines,
                    AffectedStations = Array.Empty<string>()
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing alerts");
        }

        return alerts;
    }
}

public class SncfApiOptions
{
    public string? ApiKey { get; set; }
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? TokenEndpoint { get; set; }
    public string? Scope { get; set; }
}
