using Microsoft.Extensions.Logging;

namespace DataIngestor.Infrastructure.Services;

/// <summary>
/// Service for cleaning and normalizing GTFS data
/// </summary>
public interface IGtfsCleaner
{
    Task<GtfsCleaningResult> CleanAsync(string extractPath, CancellationToken cancellationToken = default);
}

public class GtfsCleaner : IGtfsCleaner
{
    private readonly ILogger<GtfsCleaner> _logger;

    public GtfsCleaner(ILogger<GtfsCleaner> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<GtfsCleaningResult> CleanAsync(
        string extractPath,
        CancellationToken cancellationToken = default)
    {
        var result = new GtfsCleaningResult();

        try
        {
            _logger.LogInformation("Cleaning GTFS feed at {Path}", extractPath);

            // Clean each file
            await CleanFileAsync(Path.Combine(extractPath, "agency.txt"), result, cancellationToken);
            await CleanFileAsync(Path.Combine(extractPath, "stops.txt"), result, cancellationToken);
            await CleanFileAsync(Path.Combine(extractPath, "routes.txt"), result, cancellationToken);
            await CleanFileAsync(Path.Combine(extractPath, "trips.txt"), result, cancellationToken);
            await CleanFileAsync(Path.Combine(extractPath, "stop_times.txt"), result, cancellationToken);

            _logger.LogInformation(
                "GTFS cleaning completed. Issues fixed: {IssuesFixed}",
                result.IssuesFixed);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning GTFS feed");
            throw;
        }
    }

    private async Task CleanFileAsync(
        string filePath,
        GtfsCleaningResult result,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            return;
        }

        try
        {
            var lines = await File.ReadAllLinesAsync(filePath, cancellationToken);
            var cleanedLines = new List<string>();
            var isFirst = true;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    result.IssuesFixed++;
                    continue; // Skip empty lines
                }

                if (isFirst)
                {
                    // Keep header as-is
                    cleanedLines.Add(line);
                    isFirst = false;
                    continue;
                }

                // Trim whitespace
                var cleanedLine = line.Trim();

                // Remove BOM if present
                if (cleanedLine.StartsWith("\uFEFF"))
                {
                    cleanedLine = cleanedLine.Substring(1);
                    result.IssuesFixed++;
                }

                // Normalize quotes
                cleanedLine = cleanedLine.Replace("\"\"", "\"");

                cleanedLines.Add(cleanedLine);
            }

            // Write cleaned file
            await File.WriteAllLinesAsync(filePath, cleanedLines, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning file {FilePath}", filePath);
        }
    }
}

public class GtfsCleaningResult
{
    public int IssuesFixed { get; set; }
}
