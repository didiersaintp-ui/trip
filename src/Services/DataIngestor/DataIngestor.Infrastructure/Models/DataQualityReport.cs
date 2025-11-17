namespace DataIngestor.Infrastructure.Models;

/// <summary>
/// Comprehensive data quality report for GTFS feeds
/// </summary>
public class DataQualityReport
{
    /// <summary>
    /// Overall quality score (0-100)
    /// 100 = perfect quality, 0 = unusable
    /// Threshold: reject if < 60
    /// </summary>
    public int QualityScore { get; set; }

    /// <summary>
    /// Critical and high severity issues that must be fixed
    /// </summary>
    public List<DataQualityIssue> Errors { get; set; } = new();

    /// <summary>
    /// Medium and low severity issues that should be reviewed
    /// </summary>
    public List<DataQualityIssue> Warnings { get; set; } = new();

    /// <summary>
    /// Informational messages about the validation process
    /// </summary>
    public List<string> InfoMessages { get; set; } = new();

    /// <summary>
    /// Timestamp when the validation was performed
    /// </summary>
    public DateTime ValidatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Total number of issues found
    /// </summary>
    public int TotalIssues => Errors.Count + Warnings.Count;

    /// <summary>
    /// Whether the feed meets minimum quality standards
    /// </summary>
    public bool MeetsQualityStandards => QualityScore >= 60 && !Errors.Any(e => e.Severity == IssueSeverity.Critical);

    /// <summary>
    /// Gets a summary of issues by category
    /// </summary>
    public Dictionary<string, int> GetIssueSummaryByCategory()
    {
        var allIssues = Errors.Concat(Warnings);
        return allIssues
            .GroupBy(i => i.Category)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    /// <summary>
    /// Gets a summary of issues by severity
    /// </summary>
    public Dictionary<IssueSeverity, int> GetIssueSummaryBySeverity()
    {
        var allIssues = Errors.Concat(Warnings);
        return allIssues
            .GroupBy(i => i.Severity)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    /// <summary>
    /// Gets a detailed text report
    /// </summary>
    public string GetDetailedReport()
    {
        var report = new System.Text.StringBuilder();
        report.AppendLine($"=== GTFS Data Quality Report ===");
        report.AppendLine($"Quality Score: {QualityScore}/100");
        report.AppendLine($"Validated At: {ValidatedAt:yyyy-MM-dd HH:mm:ss} UTC");
        report.AppendLine($"Total Issues: {TotalIssues} ({Errors.Count} errors, {Warnings.Count} warnings)");
        report.AppendLine($"Meets Quality Standards: {(MeetsQualityStandards ? "YES" : "NO")}");
        report.AppendLine();

        if (Errors.Any())
        {
            report.AppendLine("--- ERRORS ---");
            foreach (var error in Errors.OrderByDescending(e => e.Severity).ThenBy(e => e.Category))
            {
                report.AppendLine($"[{error.Severity}] {error.Category}: {error.Message}");
                if (error.LineNumber > 0)
                    report.AppendLine($"    Location: {Path.GetFileName(error.FilePath)} line {error.LineNumber}");
            }
            report.AppendLine();
        }

        if (Warnings.Any())
        {
            report.AppendLine("--- WARNINGS ---");
            foreach (var warning in Warnings.OrderByDescending(w => w.Severity).ThenBy(w => w.Category))
            {
                report.AppendLine($"[{warning.Severity}] {warning.Category}: {warning.Message}");
                if (warning.LineNumber > 0)
                    report.AppendLine($"    Location: {Path.GetFileName(warning.FilePath)} line {warning.LineNumber}");
            }
            report.AppendLine();
        }

        if (InfoMessages.Any())
        {
            report.AppendLine("--- INFORMATION ---");
            foreach (var info in InfoMessages)
            {
                report.AppendLine($"  {info}");
            }
        }

        return report.ToString();
    }
}

/// <summary>
/// Represents a single data quality issue
/// </summary>
public class DataQualityIssue
{
    /// <summary>
    /// Severity level of the issue
    /// </summary>
    public IssueSeverity Severity { get; set; }

    /// <summary>
    /// Category of the issue (Stops, Routes, Trips, etc.)
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Detailed message describing the issue
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// File path where the issue was found
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Line number where the issue was found (0 if not applicable)
    /// </summary>
    public int LineNumber { get; set; }

    /// <summary>
    /// Suggested fix or action to resolve the issue
    /// </summary>
    public string? SuggestedFix { get; set; }

    /// <summary>
    /// Timestamp when the issue was detected
    /// </summary>
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Severity levels for data quality issues
/// </summary>
public enum IssueSeverity
{
    /// <summary>
    /// Critical issue that prevents feed from being used
    /// </summary>
    Critical = 0,

    /// <summary>
    /// High severity issue that significantly impacts data quality
    /// </summary>
    High = 1,

    /// <summary>
    /// Medium severity issue that should be addressed
    /// </summary>
    Medium = 2,

    /// <summary>
    /// Low severity issue or recommendation
    /// </summary>
    Low = 3
}
