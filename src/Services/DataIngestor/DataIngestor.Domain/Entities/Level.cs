using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a level (floor) within a station (for accessibility)
/// GTFS: levels.txt
/// </summary>
public sealed class Level : BaseEntity
{
    /// <summary>
    /// Network this level belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS level_id
    /// </summary>
    public string LevelId { get; private set; }

    /// <summary>
    /// Numeric index of level (0 = ground level, positive = above, negative = below)
    /// </summary>
    public double LevelIndex { get; private set; }

    /// <summary>
    /// Name of the level (e.g., "Mezzanine", "Platform", "Ground")
    /// </summary>
    public string? LevelName { get; private set; }

    private Level() : base()
    {
        LevelId = string.Empty;
    }

    private Level(
        Guid networkId,
        string levelId,
        double levelIndex,
        string? levelName = null) : base()
    {
        NetworkId = networkId;
        LevelId = levelId;
        LevelIndex = levelIndex;
        LevelName = levelName;
    }

    /// <summary>
    /// Creates a new level
    /// </summary>
    public static Level Create(
        Guid networkId,
        string levelId,
        double levelIndex,
        string? levelName = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(levelId))
            throw new ArgumentException("Level ID is required", nameof(levelId));

        return new Level(networkId, levelId, levelIndex, levelName);
    }

    /// <summary>
    /// True if this is the ground level
    /// </summary>
    public bool IsGroundLevel => Math.Abs(LevelIndex) < 0.001;

    /// <summary>
    /// True if level is above ground
    /// </summary>
    public bool IsAboveGround => LevelIndex > 0;

    /// <summary>
    /// True if level is below ground
    /// </summary>
    public bool IsBelowGround => LevelIndex < 0;
}
