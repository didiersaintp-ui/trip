using DataIngestor.Domain.Enums;

namespace DataIngestor.Application.DTOs;

/// <summary>
/// Data Transfer Object for GTFS feed
/// </summary>
public sealed class GtfsFeedDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FeedUrl { get; set; } = string.Empty;
    public FeedStatus Status { get; set; }
    public string? CountryCode { get; set; }
    public string? Region { get; set; }
    public string? ExternalId { get; set; }
    public string? License { get; set; }
    public DateTime? LastImportedAt { get; set; }
    public DateTime? LastImportAttemptAt { get; set; }
    public string? LastImportError { get; set; }
    public int FailureCount { get; set; }
    public bool AutoSyncEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
