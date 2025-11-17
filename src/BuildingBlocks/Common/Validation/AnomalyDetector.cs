using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Common.Validation;

/// <summary>
/// Service for detecting statistical anomalies in data
/// Uses simple statistical methods and rule-based detection
/// </summary>
public interface IAnomalyDetector
{
    /// <summary>
    /// Detects anomalies in a numeric value based on historical data
    /// </summary>
    AnomalyDetectionResult DetectNumericAnomaly(double value, NumericAnomalyContext context);

    /// <summary>
    /// Detects anomalies in GPS coordinates
    /// </summary>
    AnomalyDetectionResult DetectGpsAnomaly(double latitude, double longitude, GpsAnomalyContext context);

    /// <summary>
    /// Detects anomalies in time-series data (e.g., delays, prices)
    /// </summary>
    AnomalyDetectionResult DetectTimeSeriesAnomaly(double value, TimeSeriesContext context);

    /// <summary>
    /// Detects anomalies in categorical data (e.g., sudden change in distribution)
    /// </summary>
    AnomalyDetectionResult DetectCategoricalAnomaly(string category, CategoricalAnomalyContext context);
}

public class AnomalyDetector : IAnomalyDetector
{
    private readonly ILogger<AnomalyDetector> _logger;

    // Constants for anomaly detection
    private const double Z_SCORE_THRESHOLD = 3.0; // Values beyond 3 standard deviations are anomalies
    private const double IQR_MULTIPLIER = 1.5; // For IQR-based outlier detection
    private const double MAX_SPEED_KMH = 500; // Max reasonable vehicle speed (km/h)
    private const double MAX_DELAY_HOURS = 6; // Max reasonable delay (hours)

    public AnomalyDetector(ILogger<AnomalyDetector> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public AnomalyDetectionResult DetectNumericAnomaly(double value, NumericAnomalyContext context)
    {
        var result = new AnomalyDetectionResult { Value = value };

        try
        {
            // Rule-based checks
            if (context.MinValue.HasValue && value < context.MinValue.Value)
            {
                result.IsAnomaly = true;
                result.Severity = AnomalySeverity.High;
                result.Reason = $"Value {value} is below minimum allowed {context.MinValue.Value}";
                result.AnomalyType = AnomalyType.OutOfRange;
                return result;
            }

            if (context.MaxValue.HasValue && value > context.MaxValue.Value)
            {
                result.IsAnomaly = true;
                result.Severity = AnomalySeverity.High;
                result.Reason = $"Value {value} is above maximum allowed {context.MaxValue.Value}";
                result.AnomalyType = AnomalyType.OutOfRange;
                return result;
            }

            // Statistical checks (if historical data provided)
            if (context.HistoricalValues != null && context.HistoricalValues.Any())
            {
                var stats = CalculateStatistics(context.HistoricalValues);

                // Z-score method
                if (stats.StdDev > 0)
                {
                    var zScore = Math.Abs((value - stats.Mean) / stats.StdDev);
                    if (zScore > Z_SCORE_THRESHOLD)
                    {
                        result.IsAnomaly = true;
                        result.Severity = zScore > Z_SCORE_THRESHOLD * 2 ? AnomalySeverity.Critical : AnomalySeverity.Medium;
                        result.Reason = $"Value {value:F2} is {zScore:F2} standard deviations from mean {stats.Mean:F2}";
                        result.AnomalyType = AnomalyType.Statistical;
                        result.ZScore = zScore;
                    }
                }

                // IQR method (Interquartile Range) - more robust to outliers
                var iqrResult = DetectOutlierByIQR(value, context.HistoricalValues);
                if (iqrResult.isOutlier && !result.IsAnomaly)
                {
                    result.IsAnomaly = true;
                    result.Severity = AnomalySeverity.Medium;
                    result.Reason = $"Value {value:F2} is outside IQR range [{iqrResult.lowerBound:F2}, {iqrResult.upperBound:F2}]";
                    result.AnomalyType = AnomalyType.Statistical;
                }
            }

            if (!result.IsAnomaly)
            {
                result.Reason = "No anomaly detected";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error detecting numeric anomaly for value {Value}", value);
            result.IsAnomaly = false;
            result.Reason = $"Error during detection: {ex.Message}";
        }

        return result;
    }

    public AnomalyDetectionResult DetectGpsAnomaly(double latitude, double longitude, GpsAnomalyContext context)
    {
        var result = new AnomalyDetectionResult
        {
            Value = latitude,
            Metadata = new Dictionary<string, object>
            {
                ["latitude"] = latitude,
                ["longitude"] = longitude
            }
        };

        try
        {
            // Basic GPS validation
            if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
            {
                result.IsAnomaly = true;
                result.Severity = AnomalySeverity.Critical;
                result.Reason = $"Invalid GPS coordinates: lat={latitude}, lon={longitude}";
                result.AnomalyType = AnomalyType.OutOfRange;
                return result;
            }

            // Check for (0,0) coordinates - common error
            if (Math.Abs(latitude) < 0.001 && Math.Abs(longitude) < 0.001)
            {
                result.IsAnomaly = true;
                result.Severity = AnomalySeverity.High;
                result.Reason = "GPS coordinates at (0,0) - likely missing or invalid data";
                result.AnomalyType = AnomalyType.InvalidData;
                return result;
            }

            // Check expected region bounds (if provided)
            if (context.ExpectedBounds != null)
            {
                var bounds = context.ExpectedBounds.Value;
                if (latitude < bounds.minLat || latitude > bounds.maxLat ||
                    longitude < bounds.minLon || longitude > bounds.maxLon)
                {
                    result.IsAnomaly = true;
                    result.Severity = AnomalySeverity.Medium;
                    result.Reason = $"GPS coordinates outside expected region bounds";
                    result.AnomalyType = AnomalyType.OutOfRange;
                    return result;
                }
            }

            // Check for impossible movement speed (if previous position provided)
            if (context.PreviousPosition != null && context.TimeSinceLastPosition.HasValue)
            {
                var distance = CalculateDistance(
                    context.PreviousPosition.Value.lat,
                    context.PreviousPosition.Value.lon,
                    latitude,
                    longitude);

                var timeHours = context.TimeSinceLastPosition.Value.TotalHours;
                if (timeHours > 0)
                {
                    var speedKmh = distance / timeHours;
                    result.Metadata["speedKmh"] = speedKmh;
                    result.Metadata["distanceKm"] = distance;

                    if (speedKmh > MAX_SPEED_KMH)
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.High;
                        result.Reason = $"Impossible movement speed: {speedKmh:F1} km/h (distance: {distance:F1} km in {timeHours:F2} hours)";
                        result.AnomalyType = AnomalyType.PhysicallyImpossible;
                        return result;
                    }
                }
            }

            result.Reason = "No GPS anomaly detected";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error detecting GPS anomaly at ({Lat}, {Lon})", latitude, longitude);
            result.IsAnomaly = false;
            result.Reason = $"Error during detection: {ex.Message}";
        }

        return result;
    }

    public AnomalyDetectionResult DetectTimeSeriesAnomaly(double value, TimeSeriesContext context)
    {
        var result = new AnomalyDetectionResult { Value = value };

        try
        {
            // Domain-specific checks based on metric type
            switch (context.MetricType)
            {
                case TimeSeriesMetricType.Delay:
                    if (value < 0)
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.Medium;
                        result.Reason = $"Negative delay: {value:F1} minutes";
                        result.AnomalyType = AnomalyType.InvalidData;
                        return result;
                    }
                    if (value > MAX_DELAY_HOURS * 60) // Convert hours to minutes
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.High;
                        result.Reason = $"Excessive delay: {value:F1} minutes (> {MAX_DELAY_HOURS} hours)";
                        result.AnomalyType = AnomalyType.Unusual;
                        return result;
                    }
                    break;

                case TimeSeriesMetricType.Price:
                    if (value < 0)
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.Critical;
                        result.Reason = $"Negative price: {value:F2}";
                        result.AnomalyType = AnomalyType.InvalidData;
                        return result;
                    }
                    if (value > 1000)
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.Medium;
                        result.Reason = $"Unusually high price: {value:F2}";
                        result.AnomalyType = AnomalyType.Unusual;
                        return result;
                    }
                    break;

                case TimeSeriesMetricType.PassengerAge:
                    if (value < 0 || value > 120)
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.High;
                        result.Reason = $"Invalid age: {value}";
                        result.AnomalyType = AnomalyType.OutOfRange;
                        return result;
                    }
                    break;

                case TimeSeriesMetricType.Distance:
                    if (value < 0)
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.High;
                        result.Reason = $"Negative distance: {value:F2} km";
                        result.AnomalyType = AnomalyType.InvalidData;
                        return result;
                    }
                    if (context.IsUrbanTransport && value > 1000)
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.Medium;
                        result.Reason = $"Unusually long urban transport distance: {value:F2} km";
                        result.AnomalyType = AnomalyType.Unusual;
                        return result;
                    }
                    break;
            }

            // Use generic statistical detection for time series
            if (context.HistoricalValues != null && context.HistoricalValues.Any())
            {
                var numericContext = new NumericAnomalyContext
                {
                    HistoricalValues = context.HistoricalValues,
                    MinValue = context.MinValue,
                    MaxValue = context.MaxValue
                };

                return DetectNumericAnomaly(value, numericContext);
            }

            result.Reason = "No time series anomaly detected";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error detecting time series anomaly for value {Value}", value);
            result.IsAnomaly = false;
            result.Reason = $"Error during detection: {ex.Message}";
        }

        return result;
    }

    public AnomalyDetectionResult DetectCategoricalAnomaly(string category, CategoricalAnomalyContext context)
    {
        var result = new AnomalyDetectionResult
        {
            Value = 0,
            Metadata = new Dictionary<string, object> { ["category"] = category }
        };

        try
        {
            // Check if category is in expected set
            if (context.ExpectedCategories != null && context.ExpectedCategories.Any())
            {
                if (!context.ExpectedCategories.Contains(category, StringComparer.OrdinalIgnoreCase))
                {
                    result.IsAnomaly = true;
                    result.Severity = AnomalySeverity.Medium;
                    result.Reason = $"Unexpected category: '{category}'. Expected one of: {string.Join(", ", context.ExpectedCategories)}";
                    result.AnomalyType = AnomalyType.InvalidData;
                    return result;
                }
            }

            // Check for rare categories (if historical distribution provided)
            if (context.HistoricalDistribution != null && context.HistoricalDistribution.Any())
            {
                if (context.HistoricalDistribution.TryGetValue(category, out var frequency))
                {
                    var totalCount = context.HistoricalDistribution.Values.Sum();
                    var percentage = (double)frequency / totalCount * 100;

                    if (percentage < context.RareThresholdPercentage)
                    {
                        result.IsAnomaly = true;
                        result.Severity = AnomalySeverity.Low;
                        result.Reason = $"Rare category: '{category}' appears in only {percentage:F2}% of cases";
                        result.AnomalyType = AnomalyType.Unusual;
                        result.Metadata["frequency"] = frequency;
                        result.Metadata["percentage"] = percentage;
                    }
                }
                else
                {
                    result.IsAnomaly = true;
                    result.Severity = AnomalySeverity.Medium;
                    result.Reason = $"New category not seen in historical data: '{category}'";
                    result.AnomalyType = AnomalyType.Novel;
                }
            }

            if (!result.IsAnomaly)
            {
                result.Reason = "No categorical anomaly detected";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error detecting categorical anomaly for category {Category}", category);
            result.IsAnomaly = false;
            result.Reason = $"Error during detection: {ex.Message}";
        }

        return result;
    }

    private (double Mean, double StdDev, double Min, double Max) CalculateStatistics(IEnumerable<double> values)
    {
        var list = values.ToList();
        var mean = list.Average();
        var variance = list.Sum(v => Math.Pow(v - mean, 2)) / list.Count;
        var stdDev = Math.Sqrt(variance);
        var min = list.Min();
        var max = list.Max();

        return (mean, stdDev, min, max);
    }

    private (bool isOutlier, double lowerBound, double upperBound) DetectOutlierByIQR(double value, IEnumerable<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        var n = sorted.Count;

        if (n < 4) return (false, 0, 0); // Not enough data for IQR

        var q1Index = n / 4;
        var q3Index = (3 * n) / 4;

        var q1 = sorted[q1Index];
        var q3 = sorted[q3Index];
        var iqr = q3 - q1;

        var lowerBound = q1 - IQR_MULTIPLIER * iqr;
        var upperBound = q3 + IQR_MULTIPLIER * iqr;

        var isOutlier = value < lowerBound || value > upperBound;

        return (isOutlier, lowerBound, upperBound);
    }

    /// <summary>
    /// Calculate distance between two GPS points using Haversine formula
    /// Returns distance in kilometers
    /// </summary>
    private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Earth radius in km

        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return R * c;
    }

    private double DegreesToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}

// Context classes for different anomaly detection types

public class NumericAnomalyContext
{
    public IEnumerable<double>? HistoricalValues { get; set; }
    public double? MinValue { get; set; }
    public double? MaxValue { get; set; }
}

public class GpsAnomalyContext
{
    public (double minLat, double maxLat, double minLon, double maxLon)? ExpectedBounds { get; set; }
    public (double lat, double lon)? PreviousPosition { get; set; }
    public TimeSpan? TimeSinceLastPosition { get; set; }
}

public class TimeSeriesContext
{
    public TimeSeriesMetricType MetricType { get; set; }
    public IEnumerable<double>? HistoricalValues { get; set; }
    public double? MinValue { get; set; }
    public double? MaxValue { get; set; }
    public bool IsUrbanTransport { get; set; }
}

public class CategoricalAnomalyContext
{
    public ISet<string>? ExpectedCategories { get; set; }
    public Dictionary<string, int>? HistoricalDistribution { get; set; }
    public double RareThresholdPercentage { get; set; } = 1.0; // Categories appearing < 1% are rare
}

public enum TimeSeriesMetricType
{
    Delay,
    Price,
    PassengerAge,
    Distance,
    Other
}

// Result classes

public class AnomalyDetectionResult
{
    public bool IsAnomaly { get; set; }
    public AnomalySeverity Severity { get; set; }
    public AnomalyType AnomalyType { get; set; }
    public string Reason { get; set; } = string.Empty;
    public double Value { get; set; }
    public double? ZScore { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
}

public enum AnomalySeverity
{
    Low,
    Medium,
    High,
    Critical
}

public enum AnomalyType
{
    Statistical,        // Detected by statistical methods (z-score, IQR)
    OutOfRange,        // Value outside expected/allowed range
    InvalidData,       // Data is logically invalid (e.g., negative price)
    PhysicallyImpossible, // Violates physical laws (e.g., too fast movement)
    Unusual,           // Unusual but not necessarily wrong
    Novel              // New pattern not seen before
}
