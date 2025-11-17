using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents translations for GTFS text fields
/// GTFS: translations.txt
/// </summary>
public sealed class Translation : BaseEntity
{
    /// <summary>
    /// Network this translation belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// Name of the GTFS table (e.g., "stops", "routes")
    /// </summary>
    public string TableName { get; private set; }

    /// <summary>
    /// Name of the field to translate (e.g., "stop_name", "route_long_name")
    /// </summary>
    public string FieldName { get; private set; }

    /// <summary>
    /// Language code (ISO 639-1 or IETF BCP 47)
    /// </summary>
    public string Language { get; private set; }

    /// <summary>
    /// Translated text
    /// </summary>
    public string Translation { get; private set; }

    /// <summary>
    /// Record ID (value of the field that defines the record, optional)
    /// </summary>
    public string? RecordId { get; private set; }

    /// <summary>
    /// Record sub-ID (for tables with composite keys, optional)
    /// </summary>
    public string? RecordSubId { get; private set; }

    /// <summary>
    /// Field value (value to translate, when record_id is not used)
    /// </summary>
    public string? FieldValue { get; private set; }

    private Translation() : base()
    {
        TableName = string.Empty;
        FieldName = string.Empty;
        Language = string.Empty;
        Translation = string.Empty;
    }

    private Translation(
        Guid networkId,
        string tableName,
        string fieldName,
        string language,
        string translation,
        string? recordId = null,
        string? recordSubId = null,
        string? fieldValue = null) : base()
    {
        NetworkId = networkId;
        TableName = tableName;
        FieldName = fieldName;
        Language = language;
        Translation = translation;
        RecordId = recordId;
        RecordSubId = recordSubId;
        FieldValue = fieldValue;
    }

    /// <summary>
    /// Creates a new translation
    /// </summary>
    public static Translation Create(
        Guid networkId,
        string tableName,
        string fieldName,
        string language,
        string translation,
        string? recordId = null,
        string? recordSubId = null,
        string? fieldValue = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name is required", nameof(tableName));

        if (string.IsNullOrWhiteSpace(fieldName))
            throw new ArgumentException("Field name is required", nameof(fieldName));

        if (string.IsNullOrWhiteSpace(language))
            throw new ArgumentException("Language is required", nameof(language));

        if (string.IsNullOrWhiteSpace(translation))
            throw new ArgumentException("Translation is required", nameof(translation));

        return new Translation(networkId, tableName, fieldName, language, translation, recordId, recordSubId, fieldValue);
    }
}
