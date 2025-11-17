using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a transit agency
/// </summary>
public sealed class Agency : BaseEntity
{
    /// <summary>
    /// Network this agency belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS agency_id
    /// </summary>
    public string AgencyId { get; private set; }

    /// <summary>
    /// Full name of the transit agency
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// URL of the transit agency
    /// </summary>
    public string Url { get; private set; }

    /// <summary>
    /// Timezone where the transit agency is located
    /// </summary>
    public string Timezone { get; private set; }

    /// <summary>
    /// Primary language used by this transit agency
    /// </summary>
    public string? LanguageCode { get; private set; }

    /// <summary>
    /// Phone number for the agency
    /// </summary>
    public string? Phone { get; private set; }

    /// <summary>
    /// URL of a web page for purchasing tickets
    /// </summary>
    public string? FareUrl { get; private set; }

    /// <summary>
    /// Email address for customer service
    /// </summary>
    public string? Email { get; private set; }

    private Agency() : base()
    {
        AgencyId = string.Empty;
        Name = string.Empty;
        Url = string.Empty;
        Timezone = string.Empty;
    }

    private Agency(
        Guid networkId,
        string agencyId,
        string name,
        string url,
        string timezone,
        string? languageCode = null,
        string? phone = null,
        string? fareUrl = null,
        string? email = null) : base()
    {
        NetworkId = networkId;
        AgencyId = agencyId;
        Name = name;
        Url = url;
        Timezone = timezone;
        LanguageCode = languageCode;
        Phone = phone;
        FareUrl = fareUrl;
        Email = email;
    }

    /// <summary>
    /// Creates a new agency
    /// </summary>
    public static Agency Create(
        Guid networkId,
        string agencyId,
        string name,
        string url,
        string timezone,
        string? languageCode = null,
        string? phone = null,
        string? fareUrl = null,
        string? email = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(agencyId))
            throw new ArgumentException("Agency ID is required", nameof(agencyId));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Agency name is required", nameof(name));

        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("Agency URL is required", nameof(url));

        if (string.IsNullOrWhiteSpace(timezone))
            throw new ArgumentException("Timezone is required", nameof(timezone));

        return new Agency(networkId, agencyId, name, url, timezone, languageCode, phone, fareUrl, email);
    }

    /// <summary>
    /// Updates agency information
    /// </summary>
    public void Update(
        string? name = null,
        string? url = null,
        string? timezone = null,
        string? languageCode = null,
        string? phone = null,
        string? fareUrl = null,
        string? email = null)
    {
        if (!string.IsNullOrWhiteSpace(name))
            Name = name;

        if (!string.IsNullOrWhiteSpace(url))
            Url = url;

        if (!string.IsNullOrWhiteSpace(timezone))
            Timezone = timezone;

        LanguageCode = languageCode;
        Phone = phone;
        FareUrl = fareUrl;
        Email = email;

        MarkAsModified();
    }
}
