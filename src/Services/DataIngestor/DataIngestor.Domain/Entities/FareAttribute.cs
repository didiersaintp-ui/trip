using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents fare information
/// GTFS: fare_attributes.txt
/// </summary>
public sealed class FareAttribute : BaseEntity
{
    /// <summary>
    /// Network this fare belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS fare_id
    /// </summary>
    public string FareId { get; private set; }

    /// <summary>
    /// Fare price (in currency_type)
    /// </summary>
    public decimal Price { get; private set; }

    /// <summary>
    /// Currency type (ISO 4217)
    /// </summary>
    public string CurrencyType { get; private set; }

    /// <summary>
    /// Payment method: 0 = on board, 1 = before boarding
    /// </summary>
    public int PaymentMethod { get; private set; }

    /// <summary>
    /// Number of transfers permitted: 0 = no transfers, 1 = one transfer, 2 = two transfers, empty = unlimited
    /// </summary>
    public int? Transfers { get; private set; }

    /// <summary>
    /// Agency ID for this fare
    /// </summary>
    public Guid? AgencyId { get; private set; }

    /// <summary>
    /// Length of time in seconds before a transfer expires
    /// </summary>
    public int? TransferDuration { get; private set; }

    private FareAttribute() : base()
    {
        FareId = string.Empty;
        CurrencyType = string.Empty;
    }

    private FareAttribute(
        Guid networkId,
        string fareId,
        decimal price,
        string currencyType,
        int paymentMethod,
        int? transfers = null,
        Guid? agencyId = null,
        int? transferDuration = null) : base()
    {
        NetworkId = networkId;
        FareId = fareId;
        Price = price;
        CurrencyType = currencyType;
        PaymentMethod = paymentMethod;
        Transfers = transfers;
        AgencyId = agencyId;
        TransferDuration = transferDuration;
    }

    /// <summary>
    /// Creates a new fare attribute
    /// </summary>
    public static FareAttribute Create(
        Guid networkId,
        string fareId,
        decimal price,
        string currencyType,
        int paymentMethod,
        int? transfers = null,
        Guid? agencyId = null,
        int? transferDuration = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(fareId))
            throw new ArgumentException("Fare ID is required", nameof(fareId));

        if (price < 0)
            throw new ArgumentException("Price must be non-negative", nameof(price));

        if (string.IsNullOrWhiteSpace(currencyType))
            throw new ArgumentException("Currency type is required", nameof(currencyType));

        if (paymentMethod != 0 && paymentMethod != 1)
            throw new ArgumentException("Payment method must be 0 or 1", nameof(paymentMethod));

        return new FareAttribute(networkId, fareId, price, currencyType, paymentMethod, transfers, agencyId, transferDuration);
    }

    /// <summary>
    /// True if payment is on board
    /// </summary>
    public bool IsPaymentOnBoard => PaymentMethod == 0;

    /// <summary>
    /// True if payment is before boarding
    /// </summary>
    public bool IsPaymentBeforeBoarding => PaymentMethod == 1;

    /// <summary>
    /// True if unlimited transfers are allowed
    /// </summary>
    public bool HasUnlimitedTransfers => Transfers is null;
}
