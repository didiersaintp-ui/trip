namespace DataIngestor.Application.DTOs;

/// <summary>
/// DTO for updating a GTFS feed
/// </summary>
public sealed class UpdateGtfsFeedDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? FeedUrl { get; set; }
    public string? CountryCode { get; set; }
    public string? Region { get; set; }
    public string? License { get; set; }
}
