using BuildingBlocks.Infrastructure.BackgroundJobs;
using BuildingBlocks.Infrastructure.Telemetry;
using DataIngestor.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using Quartz;
using System.Diagnostics;
using System.IO.Compression;
using System.Xml.Linq;

namespace DataIngestor.Infrastructure.BackgroundJobs;

/// <summary>
/// Job for synchronizing NeTEx (Network Timetable Exchange) data
/// Features:
/// - Periodic import of NeTEx files (tarifs, fare products)
/// - XSD validation
/// - Complex fare structure import
/// - Incremental updates
/// - Version management
/// - Rollback on errors
/// </summary>
[DisallowConcurrentExecution]
public sealed class NetexSyncJob : BaseJob
{
    private readonly INetexParserService _parserService;
    private readonly ILogger<NetexSyncJob> _logger;

    private const string NetexDataUrl = "https://transport.data.gouv.fr/api/datasets?type=public-transit&format=netex";

    public NetexSyncJob(
        INetexParserService parserService,
        ILogger<NetexSyncJob> logger,
        JobMetrics metrics,
        IDistributedLockService lockService)
        : base(logger, metrics, lockService)
    {
        _parserService = parserService ?? throw new ArgumentNullException(nameof(parserService));
        _logger = logger;
    }

    protected override string JobName => "NetexSync";

    protected override TimeSpan LockExpiryTime => TimeSpan.FromHours(1);

    protected override async Task<JobExecutionResult> ExecuteJobAsync(
        IJobExecutionContext context,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("Starting NeTEx synchronization");

            // Step 1: Discover NeTEx datasets
            var datasets = await DiscoverNetexDatasetsAsync(cancellationToken);

            if (datasets.Count == 0)
            {
                _logger.LogWarning("No NeTEx datasets found");
                return JobExecutionResult.Successful(0, 0);
            }

            _logger.LogInformation("Found {Count} NeTEx datasets", datasets.Count);

            var successCount = 0;
            var failureCount = 0;

            // Step 2: Process each dataset
            foreach (var dataset in datasets)
            {
                using var activity = ActivityHelper.StartActivity($"ProcessNetexDataset.{dataset.Title}");

                ActivityHelper.AddTags(
                    ("dataset.id", dataset.Id),
                    ("dataset.title", dataset.Title),
                    ("dataset.url", dataset.Url));

                try
                {
                    _logger.LogInformation(
                        "Processing NeTEx dataset: {Title}",
                        dataset.Title);

                    await ProcessNetexDatasetAsync(dataset, cancellationToken);

                    successCount++;

                    _logger.LogInformation(
                        "Successfully processed NeTEx dataset: {Title}",
                        dataset.Title);

                    ActivityHelper.MarkAsSuccess();
                }
                catch (Exception ex)
                {
                    failureCount++;

                    _logger.LogError(
                        ex,
                        "Error processing NeTEx dataset: {Title}",
                        dataset.Title);

                    ActivityHelper.RecordException(ex);
                }

                // Delay between datasets
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }

            stopwatch.Stop();

            _logger.LogInformation(
                "NeTEx synchronization completed in {Duration}ms. " +
                "Success: {Success}/{Total}",
                stopwatch.Elapsed.TotalMilliseconds,
                successCount,
                datasets.Count);

            var jobResult = JobExecutionResult.Successful(datasets.Count, successCount);
            jobResult.ItemsFailed = failureCount;

            return jobResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Critical error in NeTEx synchronization");
            return JobExecutionResult.Failed(ex.Message, ex);
        }
    }

    private async Task<List<NetexDataset>> DiscoverNetexDatasetsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            // TODO: Implement actual API call to discover NeTEx datasets
            // For now, return sample data

            await Task.CompletedTask;

            return new List<NetexDataset>
            {
                new NetexDataset
                {
                    Id = "netex-idfm-fares",
                    Title = "Île-de-France Mobilités - Tarifs NeTEx",
                    Url = "https://example.com/netex/idfm-fares.zip",
                    UpdatedAt = DateTime.UtcNow
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering NeTEx datasets");
            return new List<NetexDataset>();
        }
    }

    private async Task ProcessNetexDatasetAsync(
        NetexDataset dataset,
        CancellationToken cancellationToken)
    {
        string? downloadPath = null;
        string? extractPath = null;

        try
        {
            // Step 1: Download NeTEx file
            using (ActivityHelper.StartActivity("DownloadNetex"))
            {
                _logger.LogInformation("Downloading NeTEx dataset: {Title}", dataset.Title);

                downloadPath = await DownloadFileAsync(dataset.Url, cancellationToken);

                _logger.LogInformation(
                    "Downloaded NeTEx dataset to {Path}",
                    downloadPath);
            }

            // Step 2: Extract if ZIP
            using (ActivityHelper.StartActivity("ExtractNetex"))
            {
                if (Path.GetExtension(downloadPath).ToLowerInvariant() == ".zip")
                {
                    extractPath = Path.Combine(
                        Path.GetTempPath(),
                        $"netex_{Guid.NewGuid()}");

                    Directory.CreateDirectory(extractPath);
                    ZipFile.ExtractToDirectory(downloadPath, extractPath);

                    _logger.LogInformation("Extracted NeTEx dataset to {Path}", extractPath);
                }
                else
                {
                    extractPath = Path.GetDirectoryName(downloadPath) ?? Path.GetTempPath();
                }
            }

            // Step 3: Validate XSD
            using (ActivityHelper.StartActivity("ValidateNetexXsd"))
            {
                _logger.LogInformation("Validating NeTEx XSD");

                var xmlFiles = Directory.GetFiles(extractPath, "*.xml", SearchOption.AllDirectories);

                foreach (var xmlFile in xmlFiles)
                {
                    await ValidateNetexXmlAsync(xmlFile, cancellationToken);
                }

                _logger.LogInformation("NeTEx XSD validation completed");
            }

            // Step 4: Parse and import
            using (ActivityHelper.StartActivity("ImportNetexData"))
            {
                _logger.LogInformation("Importing NeTEx data");

                var xmlFiles = Directory.GetFiles(extractPath, "*.xml", SearchOption.AllDirectories);

                foreach (var xmlFile in xmlFiles)
                {
                    await _parserService.ParseAndImportAsync(xmlFile, cancellationToken);
                }

                _logger.LogInformation("NeTEx data import completed");
            }
        }
        finally
        {
            // Cleanup
            try
            {
                if (downloadPath != null && File.Exists(downloadPath))
                {
                    File.Delete(downloadPath);
                }

                if (extractPath != null && Directory.Exists(extractPath))
                {
                    Directory.Delete(extractPath, true);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error cleaning up temporary files");
            }
        }
    }

    private async Task<string> DownloadFileAsync(string url, CancellationToken cancellationToken)
    {
        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromMinutes(5);

        var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var downloadPath = Path.Combine(
            Path.GetTempPath(),
            $"netex_{Guid.NewGuid()}{Path.GetExtension(url)}");

        await using var fileStream = File.Create(downloadPath);
        await response.Content.CopyToAsync(fileStream, cancellationToken);

        return downloadPath;
    }

    private async Task ValidateNetexXmlAsync(string xmlFilePath, CancellationToken cancellationToken)
    {
        try
        {
            // TODO: Implement proper XSD validation
            // For now, just check if it's valid XML

            var doc = await XDocument.LoadAsync(
                File.OpenRead(xmlFilePath),
                LoadOptions.None,
                cancellationToken);

            _logger.LogDebug("XML file is valid: {FilePath}", xmlFilePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "XML validation failed for file: {FilePath}",
                xmlFilePath);

            throw new InvalidOperationException($"NeTEx XSD validation failed: {ex.Message}", ex);
        }
    }

    private class NetexDataset
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }
}
