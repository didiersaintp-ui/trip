using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a transfer rule between stops
/// GTFS: transfers.txt
/// </summary>
public sealed class Transfer : BaseEntity
{
    /// <summary>
    /// Network this transfer belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// From stop ID
    /// </summary>
    public Guid FromStopId { get; private set; }

    /// <summary>
    /// GTFS from_stop_id
    /// </summary>
    public string GtfsFromStopId { get; private set; }

    /// <summary>
    /// To stop ID
    /// </summary>
    public Guid ToStopId { get; private set; }

    /// <summary>
    /// GTFS to_stop_id
    /// </summary>
    public string GtfsToStopId { get; private set; }

    /// <summary>
    /// Transfer type:
    /// 0 = recommended transfer point
    /// 1 = timed transfer (vehicle waits)
    /// 2 = minimum transfer time required
    /// 3 = transfer not possible
    /// </summary>
    public int TransferType { get; private set; }

    /// <summary>
    /// Minimum time required to transfer (in seconds)
    /// </summary>
    public int? MinTransferTime { get; private set; }

    /// <summary>
    /// From route ID (optional)
    /// </summary>
    public Guid? FromRouteId { get; private set; }

    /// <summary>
    /// To route ID (optional)
    /// </summary>
    public Guid? ToRouteId { get; private set; }

    /// <summary>
    /// From trip ID (optional)
    /// </summary>
    public Guid? FromTripId { get; private set; }

    /// <summary>
    /// To trip ID (optional)
    /// </summary>
    public Guid? ToTripId { get; private set; }

    private Transfer() : base()
    {
        GtfsFromStopId = string.Empty;
        GtfsToStopId = string.Empty;
    }

    private Transfer(
        Guid networkId,
        Guid fromStopId,
        string gtfsFromStopId,
        Guid toStopId,
        string gtfsToStopId,
        int transferType,
        int? minTransferTime = null,
        Guid? fromRouteId = null,
        Guid? toRouteId = null,
        Guid? fromTripId = null,
        Guid? toTripId = null) : base()
    {
        NetworkId = networkId;
        FromStopId = fromStopId;
        GtfsFromStopId = gtfsFromStopId;
        ToStopId = toStopId;
        GtfsToStopId = gtfsToStopId;
        TransferType = transferType;
        MinTransferTime = minTransferTime;
        FromRouteId = fromRouteId;
        ToRouteId = toRouteId;
        FromTripId = fromTripId;
        ToTripId = toTripId;
    }

    /// <summary>
    /// Creates a new transfer
    /// </summary>
    public static Transfer Create(
        Guid networkId,
        Guid fromStopId,
        string gtfsFromStopId,
        Guid toStopId,
        string gtfsToStopId,
        int transferType,
        int? minTransferTime = null,
        Guid? fromRouteId = null,
        Guid? toRouteId = null,
        Guid? fromTripId = null,
        Guid? toTripId = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (fromStopId == Guid.Empty)
            throw new ArgumentException("From stop ID is required", nameof(fromStopId));

        if (toStopId == Guid.Empty)
            throw new ArgumentException("To stop ID is required", nameof(toStopId));

        if (string.IsNullOrWhiteSpace(gtfsFromStopId))
            throw new ArgumentException("GTFS from stop ID is required", nameof(gtfsFromStopId));

        if (string.IsNullOrWhiteSpace(gtfsToStopId))
            throw new ArgumentException("GTFS to stop ID is required", nameof(gtfsToStopId));

        if (transferType < 0 || transferType > 3)
            throw new ArgumentException("Transfer type must be 0, 1, 2, or 3", nameof(transferType));

        return new Transfer(networkId, fromStopId, gtfsFromStopId, toStopId, gtfsToStopId, transferType,
            minTransferTime, fromRouteId, toRouteId, fromTripId, toTripId);
    }

    /// <summary>
    /// True if transfer is recommended
    /// </summary>
    public bool IsRecommended => TransferType == 0;

    /// <summary>
    /// True if transfer is timed (vehicle waits)
    /// </summary>
    public bool IsTimed => TransferType == 1;

    /// <summary>
    /// True if minimum time is required
    /// </summary>
    public bool RequiresMinimumTime => TransferType == 2;

    /// <summary>
    /// True if transfer is not possible
    /// </summary>
    public bool IsNotPossible => TransferType == 3;
}
