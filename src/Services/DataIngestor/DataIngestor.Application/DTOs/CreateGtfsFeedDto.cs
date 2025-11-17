namespace DataIngestor.Application.DTOs;

/// <summary>
/// DTO for creating a GTFS feed
/// </summary>
public sealed class CreateGtfsFeedDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FeedUrl { get; set; } = string.Empty;
    public string? CountryCode { get; set; }
    public string? Region { get; set; }
    public string? ExternalId { get; set; }
    public string? License { get; set; }
}
