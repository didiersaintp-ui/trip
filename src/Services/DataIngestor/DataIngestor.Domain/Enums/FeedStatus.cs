namespace DataIngestor.Domain.Enums;

/// <summary>
/// Status of a GTFS feed
/// </summary>
public enum FeedStatus
{
    /// <summary>
    /// Feed has been registered but not yet processed
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Feed is currently being downloaded
    /// </summary>
    Downloading = 1,

    /// <summary>
    /// Feed is being parsed and imported
    /// </summary>
    Importing = 2,

    /// <summary>
    /// Feed has been successfully imported
    /// </summary>
    Active = 3,

    /// <summary>
    /// Feed import failed
    /// </summary>
    Failed = 4,

    /// <summary>
    /// Feed has been deactivated
    /// </summary>
    Inactive = 5
}
