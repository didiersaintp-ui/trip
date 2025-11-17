using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Services;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Infrastructure.Services;

/// <summary>
/// Implementation of INetexParserService for French NeTEx format
/// Note: This is a basic implementation. Full NeTEx parsing is complex and should be extended.
/// </summary>
public sealed class NetexParserService : INetexParserService
{
    private readonly ILogger<NetexParserService> _logger;

    public NetexParserService(ILogger<NetexParserService> logger)
    {
        _logger = logger;
    }

    public Task<Network> ParseAsync(Guid feedId, string filePath, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("NeTEx parsing is not yet fully implemented");
        throw new NotImplementedException(
            "NeTEx parsing is not yet implemented. " +
            "This requires XML parsing of complex NeTEx profiles (French, Nordic, etc.). " +
            "Consider using GTFS format or implementing a full NeTEx parser.");
    }

    public Task<bool> ValidateAsync(string filePath, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("NeTEx validation is not yet fully implemented");

        // Basic file existence check
        if (!File.Exists(filePath) && !Directory.Exists(filePath))
        {
            return Task.FromResult(false);
        }

        // Check if file is XML
        if (File.Exists(filePath))
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            if (extension != ".xml")
            {
                return Task.FromResult(false);
            }
        }

        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<string>> GetValidationErrorsAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();

        if (!File.Exists(filePath) && !Directory.Exists(filePath))
        {
            errors.Add($"File or directory not found: {filePath}");
        }

        if (!errors.Any())
        {
            errors.Add("NeTEx parsing is not yet fully implemented");
        }

        return Task.FromResult<IReadOnlyList<string>>(errors);
    }
}
