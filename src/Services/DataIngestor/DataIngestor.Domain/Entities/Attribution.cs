using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents attribution information for the dataset
/// GTFS: attributions.txt
/// </summary>
public sealed class Attribution : BaseEntity
{
    /// <summary>
    /// Network this attribution belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS attribution_id
    /// </summary>
    public string? AttributionId { get; private set; }

    /// <summary>
    /// Agency to which attribution applies (optional)
    /// </summary>
    public Guid? AgencyId { get; private set; }

    /// <summary>
    /// Route to which attribution applies (optional)
    /// </summary>
    public Guid? RouteId { get; private set; }

    /// <summary>
    /// Trip to which attribution applies (optional)
    /// </summary>
    public Guid? TripId { get; private set; }

    /// <summary>
    /// Name of the organization
    /// </summary>
    public string OrganizationName { get; private set; }

    /// <summary>
    /// Role of the organization: 0 = unknown, 1 = producer, 2 = operator, 3 = authority, 4 = data provider
    /// </summary>
    public int? IsProducer { get; private set; }

    public int? IsOperator { get; private set; }

    public int? IsAuthority { get; private set; }

    /// <summary>
    /// URL of the organization
    /// </summary>
    public string? OrganizationUrl { get; private set; }

    /// <summary>
    /// Email of the organization
    /// </summary>
    public string? OrganizationEmail { get; private set; }

    /// <summary>
    /// Phone number of the organization
    /// </summary>
    public string? OrganizationPhone { get; private set; }

    private Attribution() : base()
    {
        OrganizationName = string.Empty;
    }

    private Attribution(
        Guid networkId,
        string organizationName,
        string? attributionId = null,
        Guid? agencyId = null,
        Guid? routeId = null,
        Guid? tripId = null,
        int? isProducer = null,
        int? isOperator = null,
        int? isAuthority = null,
        string? organizationUrl = null,
        string? organizationEmail = null,
        string? organizationPhone = null) : base()
    {
        NetworkId = networkId;
        AttributionId = attributionId;
        AgencyId = agencyId;
        RouteId = routeId;
        TripId = tripId;
        OrganizationName = organizationName;
        IsProducer = isProducer;
        IsOperator = isOperator;
        IsAuthority = isAuthority;
        OrganizationUrl = organizationUrl;
        OrganizationEmail = organizationEmail;
        OrganizationPhone = organizationPhone;
    }

    /// <summary>
    /// Creates a new attribution
    /// </summary>
    public static Attribution Create(
        Guid networkId,
        string organizationName,
        string? attributionId = null,
        Guid? agencyId = null,
        Guid? routeId = null,
        Guid? tripId = null,
        int? isProducer = null,
        int? isOperator = null,
        int? isAuthority = null,
        string? organizationUrl = null,
        string? organizationEmail = null,
        string? organizationPhone = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(organizationName))
            throw new ArgumentException("Organization name is required", nameof(organizationName));

        return new Attribution(networkId, organizationName, attributionId, agencyId, routeId, tripId,
            isProducer, isOperator, isAuthority, organizationUrl, organizationEmail, organizationPhone);
    }
}
