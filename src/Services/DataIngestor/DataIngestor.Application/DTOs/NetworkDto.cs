namespace DataIngestor.Application.DTOs;

/// <summary>
/// Data Transfer Object for Network
/// </summary>
public sealed class NetworkDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid GtfsFeedId { get; set; }
    public string Timezone { get; set; } = string.Empty;
    public string? LanguageCode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? WebsiteUrl { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
