using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace DataIngestor.Infrastructure.Services;

/// <summary>
/// Client for transport.data.gouv.fr API to discover GTFS feeds
/// </summary>
public class TransportDataGouvClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TransportDataGouvClient> _logger;
    private const string BaseUrl = "https://transport.data.gouv.fr/api";

    public TransportDataGouvClient(
        HttpClient httpClient,
        ILogger<TransportDataGouvClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _httpClient.BaseAddress = new Uri(BaseUrl);
    }

    /// <summary>
    /// Get all GTFS datasets
    /// </summary>
    public async Task<List<GtfsDataset>> GetGtfsDatasetsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Fetching GTFS datasets from transport.data.gouv.fr");

            var response = await _httpClient.GetFromJsonAsync<DatasetsResponse>(
                "/datasets?type=public-transit",
                cancellationToken);

            if (response?.Datasets == null)
            {
                _logger.LogWarning("No datasets returned from API");
                return new List<GtfsDataset>();
            }

            var gtfsDatasets = response.Datasets
                .Where(d => d.Resources?.Any(r => r.Format?.ToLowerInvariant() == "gtfs") == true)
                .Select(d => new GtfsDataset
                {
                    Id = d.Id,
                    Slug = d.Slug,
                    Title = d.Title,
                    Description = d.Description,
                    Organization = d.Organization?.Name,
                    Resources = d.Resources
                        .Where(r => r.Format?.ToLowerInvariant() == "gtfs")
                        .Select(r => new GtfsResource
                        {
                            Id = r.Id,
                            Title = r.Title,
                            Url = r.Url,
                            Format = r.Format,
                            UpdatedAt = r.UpdatedAt,
                            Metadata = r.Metadata
                        })
                        .ToList()
                })
                .ToList();

            _logger.LogInformation(
                "Found {Count} GTFS datasets with {ResourceCount} resources",
                gtfsDatasets.Count,
                gtfsDatasets.Sum(d => d.Resources.Count));

            return gtfsDatasets;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching GTFS datasets");
            throw;
        }
    }

    /// <summary>
    /// Get GTFS-RT feeds
    /// </summary>
    public async Task<List<GtfsRtFeed>> GetGtfsRtFeedsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Fetching GTFS-RT feeds from transport.data.gouv.fr");

            var response = await _httpClient.GetFromJsonAsync<DatasetsResponse>(
                "/datasets?type=public-transit&realtime=true",
                cancellationToken);

            if (response?.Datasets == null)
            {
                return new List<GtfsRtFeed>();
            }

            var rtFeeds = new List<GtfsRtFeed>();

            foreach (var dataset in response.Datasets)
            {
                if (dataset.Resources == null) continue;

                var rtResources = dataset.Resources
                    .Where(r => r.Format?.ToLowerInvariant() == "gtfs-rt")
                    .ToList();

                foreach (var resource in rtResources)
                {
                    rtFeeds.Add(new GtfsRtFeed
                    {
                        Id = resource.Id,
                        Title = resource.Title,
                        Url = resource.Url,
                        DatasetId = dataset.Id,
                        DatasetTitle = dataset.Title,
                        Organization = dataset.Organization?.Name,
                        FeedType = DetermineFeedType(resource.Title),
                        UpdatedAt = resource.UpdatedAt
                    });
                }
            }

            _logger.LogInformation("Found {Count} GTFS-RT feeds", rtFeeds.Count);

            return rtFeeds;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching GTFS-RT feeds");
            throw;
        }
    }

    private static string DetermineFeedType(string? title)
    {
        if (string.IsNullOrEmpty(title))
            return "All";

        title = title.ToLowerInvariant();

        if (title.Contains("trip") || title.Contains("horaire"))
            return "TripUpdate";
        if (title.Contains("vehicle") || title.Contains("position"))
            return "VehiclePosition";
        if (title.Contains("alert") || title.Contains("perturbation"))
            return "Alert";

        return "All";
    }

    private class DatasetsResponse
    {
        [JsonPropertyName("datasets")]
        public List<DatasetDto>? Datasets { get; set; }
    }

    private class DatasetDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("slug")]
        public string Slug { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("organization")]
        public OrganizationDto? Organization { get; set; }

        [JsonPropertyName("resources")]
        public List<ResourceDto>? Resources { get; set; }
    }

    private class OrganizationDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private class ResourceDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("format")]
        public string? Format { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTime? UpdatedAt { get; set; }

        [JsonPropertyName("metadata")]
        public Dictionary<string, object>? Metadata { get; set; }
    }
}

public class GtfsDataset
{
    public string Id { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Organization { get; set; }
    public List<GtfsResource> Resources { get; set; } = new();
}

public class GtfsResource
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? Format { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

public class GtfsRtFeed
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string DatasetId { get; set; } = string.Empty;
    public string DatasetTitle { get; set; } = string.Empty;
    public string? Organization { get; set; }
    public string FeedType { get; set; } = "All";
    public DateTime? UpdatedAt { get; set; }
}
