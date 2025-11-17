using DataIngestor.Domain.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using Polly.Timeout;
using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace DataIngestor.Infrastructure.Clients;

/// <summary>
/// Complete implementation of transport.data.gouv.fr API client
/// </summary>
public sealed class TransportDataGouvClient : ITransportDataGouvClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<TransportDataGouvClient> _logger;
    private readonly TransportDataGouvOptions _options;
    private readonly IAsyncPolicy<HttpResponseMessage> _resiliencePolicy;

    private const string BaseUrl = "https://transport.data.gouv.fr/api";

    public string DataSourceName => "transport.data.gouv.fr";

    public TransportDataGouvClient(
        IHttpClientFactory httpClientFactory,
        ILogger<TransportDataGouvClient> logger,
        IOptions<TransportDataGouvOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _options = options.Value;

        // Configure resilience policy: retry + circuit breaker + timeout
        var retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode && (int)r.StatusCode >= 500)
            .Or<HttpRequestException>()
            .Or<TimeoutException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "Request failed (attempt {Attempt}/3). Waiting {Delay}s before retry. Status: {Status}",
                        retryCount, timespan.TotalSeconds, outcome.Result?.StatusCode);
                });

        var circuitBreakerPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30),
                onBreak: (outcome, duration) =>
                {
                    _logger.LogError("Circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("Circuit breaker reset");
                });

        var timeoutPolicy = Policy
            .TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        _resiliencePolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy, timeoutPolicy);
    }

    public async Task<DataSourceHealthStatus> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.GetAsync($"{BaseUrl}/datasets?page_size=1", cancellationToken);

            sw.Stop();

            return new DataSourceHealthStatus
            {
                IsHealthy = response.IsSuccessStatusCode,
                Message = response.IsSuccessStatusCode
                    ? "API accessible"
                    : $"API returned status {response.StatusCode}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Health check failed");

            return new DataSourceHealthStatus
            {
                IsHealthy = false,
                Message = $"Health check failed: {ex.Message}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
    }

    public async Task<TransportDataGouvResponse> GetDatasetsAsync(
        DatasetFilter? filter = null,
        int page = 1,
        int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Fetching datasets: page={Page}, pageSize={PageSize}, filter={Filter}",
            page, pageSize, filter);

        try
        {
            var client = _httpClientFactory.CreateClient();

            // Build query string
            var queryParams = new List<string>
            {
                $"page={page}",
                $"page_size={pageSize}"
            };

            if (!string.IsNullOrWhiteSpace(filter?.Type))
                queryParams.Add($"type={Uri.EscapeDataString(filter.Type)}");

            if (!string.IsNullOrWhiteSpace(filter?.Region))
                queryParams.Add($"region={Uri.EscapeDataString(filter.Region)}");

            if (!string.IsNullOrWhiteSpace(filter?.SearchQuery))
                queryParams.Add($"q={Uri.EscapeDataString(filter.SearchQuery)}");

            var url = $"{BaseUrl}/datasets?{string.Join("&", queryParams)}";

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);

            var datasets = ParseDatasets(jsonResponse);

            var totalCount = jsonResponse.TryGetProperty("meta", out var meta) &&
                           meta.TryGetProperty("total", out var total)
                ? total.GetInt32()
                : datasets.Count;

            _logger.LogInformation("Fetched {Count} datasets (total: {Total})", datasets.Count, totalCount);

            return new TransportDataGouvResponse
            {
                Datasets = datasets,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                HasMorePages = (page * pageSize) < totalCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching datasets");
            throw;
        }
    }

    public async Task<TransportDataset?> GetDatasetByIdAsync(
        string datasetId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching dataset: {DatasetId}", datasetId);

        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"{BaseUrl}/datasets/{Uri.EscapeDataString(datasetId)}";

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Dataset not found: {DatasetId}", datasetId);
                return null;
            }

            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);

            return ParseDataset(jsonResponse);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching dataset {DatasetId}", datasetId);
            throw;
        }
    }

    public async Task<DownloadResult> DownloadGtfsAsync(
        string downloadUrl,
        string destinationPath,
        DownloadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new DownloadOptions();

        _logger.LogInformation("Downloading GTFS from {Url} to {Path}", downloadUrl, destinationPath);

        var sw = Stopwatch.StartNew();
        var retryCount = 0;

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

            // Ensure destination directory exists
            var directory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Download with retry
            HttpResponseMessage? response = null;
            for (int attempt = 0; attempt <= options.MaxRetries; attempt++)
            {
                try
                {
                    // Support for resume if file partially downloaded
                    long existingSize = 0;
                    if (options.ResumeSupported && File.Exists(destinationPath))
                    {
                        existingSize = new FileInfo(destinationPath).Length;
                        if (existingSize > 0)
                        {
                            var request = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
                            request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(existingSize, null);
                            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                        }
                    }

                    if (response == null)
                    {
                        response = await client.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    }

                    response.EnsureSuccessStatusCode();
                    break;
                }
                catch (Exception ex) when (attempt < options.MaxRetries)
                {
                    retryCount++;
                    _logger.LogWarning(ex, "Download attempt {Attempt} failed, retrying...", attempt + 1);
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken);
                }
            }

            if (response == null)
            {
                throw new InvalidOperationException("Failed to download after retries");
            }

            // Download to temporary file first
            var tempPath = destinationPath + ".tmp";
            var fileMode = File.Exists(tempPath) ? FileMode.Append : FileMode.Create;

            await using (var fileStream = new FileStream(tempPath, fileMode, FileAccess.Write, FileShare.None))
            {
                await response.Content.CopyToAsync(fileStream, cancellationToken);
            }

            var fileInfo = new FileInfo(tempPath);

            // Verify checksum if requested
            var checksumVerified = false;
            if (options.VerifyChecksum && response.Content.Headers.ContentMD5 != null)
            {
                checksumVerified = await VerifyChecksumAsync(tempPath, response.Content.Headers.ContentMD5, "md5");
                if (!checksumVerified)
                {
                    _logger.LogError("Checksum verification failed for {Url}", downloadUrl);
                    File.Delete(tempPath);
                    throw new InvalidOperationException("Checksum verification failed");
                }
            }

            // Auto-decompress if ZIP file
            var wasDecompressed = false;
            if (options.AutoDecompress && destinationPath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                var extractPath = Path.GetDirectoryName(destinationPath) ?? ".";
                ZipFile.ExtractToDirectory(tempPath, extractPath, overwriteFiles: true);
                wasDecompressed = true;
                _logger.LogInformation("Decompressed ZIP to {Path}", extractPath);
            }

            // Move temp file to final destination
            if (File.Exists(destinationPath))
            {
                File.Delete(destinationPath);
            }
            File.Move(tempPath, destinationPath);

            sw.Stop();

            _logger.LogInformation(
                "Download completed: {Size} bytes in {Duration}s (retries: {Retries})",
                fileInfo.Length, sw.Elapsed.TotalSeconds, retryCount);

            return new DownloadResult
            {
                FilePath = destinationPath,
                FileSize = fileInfo.Length,
                ChecksumVerified = checksumVerified,
                WasDecompressed = wasDecompressed,
                DownloadDuration = sw.Elapsed,
                RetryCount = retryCount
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Error downloading GTFS from {Url}", downloadUrl);
            throw;
        }
    }

    public async Task<IReadOnlyList<DiscoveredFeed>> DiscoverAllFeedsAsync(
        string? region = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Discovering all GTFS feeds for France (region: {Region})", region ?? "all");

        var allFeeds = new List<DiscoveredFeed>();
        var page = 1;
        const int pageSize = 100;
        bool hasMorePages;

        try
        {
            do
            {
                var filter = new DatasetFilter
                {
                    Type = "gtfs",
                    Region = region
                };

                var response = await GetDatasetsAsync(filter, page, pageSize, cancellationToken);

                foreach (var dataset in response.Datasets)
                {
                    foreach (var resource in dataset.Resources.Where(r =>
                        r.Format.Equals("GTFS", StringComparison.OrdinalIgnoreCase)))
                    {
                        allFeeds.Add(new DiscoveredFeed
                        {
                            ExternalId = dataset.Id,
                            Name = dataset.Title,
                            Description = dataset.Description,
                            FeedUrl = resource.Url,
                            CountryCode = "FR",
                            Region = dataset.Regions.FirstOrDefault(),
                            License = dataset.License,
                            LastUpdated = resource.LastModified
                        });
                    }
                }

                hasMorePages = response.HasMorePages;
                page++;

                // Rate limiting
                if (hasMorePages)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(_options.RateLimitDelayMs), cancellationToken);
                }

            } while (hasMorePages);

            _logger.LogInformation("Discovered {Count} GTFS feeds", allFeeds.Count);
            return allFeeds;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering feeds");
            throw;
        }
    }

    private IReadOnlyList<TransportDataset> ParseDatasets(JsonElement json)
    {
        var datasets = new List<TransportDataset>();

        if (!json.TryGetProperty("data", out var dataArray))
        {
            return datasets;
        }

        foreach (var datasetJson in dataArray.EnumerateArray())
        {
            try
            {
                var dataset = ParseDataset(datasetJson);
                if (dataset != null)
                {
                    datasets.Add(dataset);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error parsing dataset, skipping");
            }
        }

        return datasets;
    }

    private TransportDataset? ParseDataset(JsonElement json)
    {
        if (!json.TryGetProperty("id", out var idProp))
        {
            return null;
        }

        var id = idProp.GetString();
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var title = json.TryGetProperty("title", out var titleProp)
            ? titleProp.GetString() ?? "Unknown"
            : "Unknown";

        var resources = new List<DatasetResource>();
        if (json.TryGetProperty("resources", out var resourcesArray))
        {
            foreach (var resourceJson in resourcesArray.EnumerateArray())
            {
                var resource = ParseResource(resourceJson);
                if (resource != null)
                {
                    resources.Add(resource);
                }
            }
        }

        var regions = new List<string>();
        if (json.TryGetProperty("regions", out var regionsArray))
        {
            foreach (var region in regionsArray.EnumerateArray())
            {
                var regionStr = region.GetString();
                if (!string.IsNullOrWhiteSpace(regionStr))
                {
                    regions.Add(regionStr);
                }
            }
        }

        var types = new List<string>();
        if (json.TryGetProperty("types", out var typesArray))
        {
            foreach (var type in typesArray.EnumerateArray())
            {
                var typeStr = type.GetString();
                if (!string.IsNullOrWhiteSpace(typeStr))
                {
                    types.Add(typeStr);
                }
            }
        }

        DatasetOrganization? organization = null;
        if (json.TryGetProperty("organization", out var orgJson))
        {
            organization = ParseOrganization(orgJson);
        }

        return new TransportDataset
        {
            Id = id,
            Title = title,
            Description = json.TryGetProperty("description", out var desc) ? desc.GetString() : null,
            Slug = json.TryGetProperty("slug", out var slug) ? slug.GetString() : null,
            License = json.TryGetProperty("license", out var license) ? license.GetString() : null,
            Regions = regions,
            Types = types,
            Resources = resources,
            CreatedAt = json.TryGetProperty("created_at", out var created) && DateTime.TryParse(created.GetString(), out var createdDate) ? createdDate : null,
            UpdatedAt = json.TryGetProperty("updated_at", out var updated) && DateTime.TryParse(updated.GetString(), out var updatedDate) ? updatedDate : null,
            Organization = organization
        };
    }

    private DatasetResource? ParseResource(JsonElement json)
    {
        if (!json.TryGetProperty("id", out var idProp) ||
            !json.TryGetProperty("url", out var urlProp) ||
            !json.TryGetProperty("format", out var formatProp))
        {
            return null;
        }

        var id = idProp.GetString();
        var url = urlProp.GetString();
        var format = formatProp.GetString();

        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(format))
        {
            return null;
        }

        return new DatasetResource
        {
            Id = id,
            Url = url,
            Format = format,
            Title = json.TryGetProperty("title", out var title) ? title.GetString() : null,
            FileSize = json.TryGetProperty("filesize", out var size) ? size.GetInt64() : null,
            Checksum = json.TryGetProperty("checksum", out var checksum) ? checksum.GetString() : null,
            ChecksumType = json.TryGetProperty("checksum_type", out var checksumType) ? checksumType.GetString() : null,
            LastModified = json.TryGetProperty("last_modified", out var lastMod) && DateTime.TryParse(lastMod.GetString(), out var lastModDate) ? lastModDate : null
        };
    }

    private DatasetOrganization? ParseOrganization(JsonElement json)
    {
        if (!json.TryGetProperty("id", out var idProp) ||
            !json.TryGetProperty("name", out var nameProp))
        {
            return null;
        }

        var id = idProp.GetString();
        var name = nameProp.GetString();

        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return new DatasetOrganization
        {
            Id = id,
            Name = name,
            Logo = json.TryGetProperty("logo", out var logo) ? logo.GetString() : null
        };
    }

    private async Task<bool> VerifyChecksumAsync(string filePath, byte[] expectedChecksum, string checksumType)
    {
        try
        {
            byte[] actualChecksum;

            if (checksumType.Equals("md5", StringComparison.OrdinalIgnoreCase))
            {
                using var md5 = MD5.Create();
                await using var stream = File.OpenRead(filePath);
                actualChecksum = await md5.ComputeHashAsync(stream);
            }
            else if (checksumType.Equals("sha256", StringComparison.OrdinalIgnoreCase))
            {
                using var sha256 = SHA256.Create();
                await using var stream = File.OpenRead(filePath);
                actualChecksum = await sha256.ComputeHashAsync(stream);
            }
            else
            {
                _logger.LogWarning("Unsupported checksum type: {Type}", checksumType);
                return false;
            }

            return actualChecksum.SequenceEqual(expectedChecksum);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying checksum");
            return false;
        }
    }
}

public class TransportDataGouvOptions
{
    public int TimeoutSeconds { get; set; } = 300;
    public int RateLimitDelayMs { get; set; } = 100;
}
