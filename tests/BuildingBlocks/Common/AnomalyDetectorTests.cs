using BuildingBlocks.Common.Validation;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace BuildingBlocks.Common.Tests.Validation;

/// <summary>
/// Tests for AnomalyDetector
/// Validates anomaly detection algorithms and edge cases
/// </summary>
public class AnomalyDetectorTests
{
    private readonly AnomalyDetector _detector;

    public AnomalyDetectorTests()
    {
        _detector = new AnomalyDetector(NullLogger<AnomalyDetector>.Instance);
    }

    #region Numeric Anomaly Detection

    [Fact]
    public void DetectNumericAnomaly_WithValueBelowMinimum_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new NumericAnomalyContext
        {
            MinValue = 0,
            MaxValue = 100
        };

        // Act
        var result = _detector.DetectNumericAnomaly(-5, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.High);
        result.AnomalyType.Should().Be(AnomalyType.OutOfRange);
        result.Reason.Should().Contain("below minimum");
    }

    [Fact]
    public void DetectNumericAnomaly_WithValueAboveMaximum_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new NumericAnomalyContext
        {
            MinValue = 0,
            MaxValue = 100
        };

        // Act
        var result = _detector.DetectNumericAnomaly(150, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.High);
        result.AnomalyType.Should().Be(AnomalyType.OutOfRange);
    }

    [Fact]
    public void DetectNumericAnomaly_WithValueInRange_ShouldNotDetectAnomaly()
    {
        // Arrange
        var context = new NumericAnomalyContext
        {
            MinValue = 0,
            MaxValue = 100
        };

        // Act
        var result = _detector.DetectNumericAnomaly(50, context);

        // Assert
        result.IsAnomaly.Should().BeFalse();
    }

    [Fact]
    public void DetectNumericAnomaly_WithStatisticalOutlier_ShouldDetectAnomaly()
    {
        // Arrange - Normal distribution around 50, with one extreme outlier
        var historicalValues = new List<double>
        {
            48, 49, 50, 51, 52, 50, 49, 51, 50, 48
        };
        var context = new NumericAnomalyContext
        {
            HistoricalValues = historicalValues
        };

        // Act - Value of 200 is clearly an outlier (> 3 standard deviations)
        var result = _detector.DetectNumericAnomaly(200, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.AnomalyType.Should().Be(AnomalyType.Statistical);
        result.ZScore.Should().BeGreaterThan(3.0);
    }

    [Fact]
    public void DetectNumericAnomaly_WithNormalValue_ShouldNotDetectAnomaly()
    {
        // Arrange
        var historicalValues = new List<double>
        {
            48, 49, 50, 51, 52, 50, 49, 51, 50, 48
        };
        var context = new NumericAnomalyContext
        {
            HistoricalValues = historicalValues
        };

        // Act - Value of 50.5 is within normal range
        var result = _detector.DetectNumericAnomaly(50.5, context);

        // Assert
        result.IsAnomaly.Should().BeFalse();
    }

    #endregion

    #region GPS Anomaly Detection

    [Theory]
    [InlineData(-91, 0)]   // Latitude too low
    [InlineData(91, 0)]    // Latitude too high
    [InlineData(0, -181)]  // Longitude too low
    [InlineData(0, 181)]   // Longitude too high
    public void DetectGpsAnomaly_WithInvalidCoordinates_ShouldDetectAnomaly(double lat, double lon)
    {
        // Arrange
        var context = new GpsAnomalyContext();

        // Act
        var result = _detector.DetectGpsAnomaly(lat, lon, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.Critical);
        result.AnomalyType.Should().Be(AnomalyType.OutOfRange);
    }

    [Fact]
    public void DetectGpsAnomaly_WithZeroZeroCoordinates_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new GpsAnomalyContext();

        // Act
        var result = _detector.DetectGpsAnomaly(0.0, 0.0, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.High);
        result.Reason.Should().Contain("(0,0)");
    }

    [Fact]
    public void DetectGpsAnomaly_WithValidCoordinates_ShouldNotDetectAnomaly()
    {
        // Arrange - Paris coordinates
        var context = new GpsAnomalyContext();

        // Act
        var result = _detector.DetectGpsAnomaly(48.8566, 2.3522, context);

        // Assert
        result.IsAnomaly.Should().BeFalse();
    }

    [Fact]
    public void DetectGpsAnomaly_WithImpossibleSpeed_ShouldDetectAnomaly()
    {
        // Arrange - Vehicle moved 600 km in 1 hour (impossible for ground transport)
        var context = new GpsAnomalyContext
        {
            PreviousPosition = (48.8566, 2.3522), // Paris
            TimeSinceLastPosition = TimeSpan.FromHours(1)
        };

        // Act - Now in Marseille (800 km away)
        var result = _detector.DetectGpsAnomaly(43.2965, 5.3698, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.High);
        result.AnomalyType.Should().Be(AnomalyType.PhysicallyImpossible);
        result.Metadata["speedKmh"].Should().BeOfType<double>();
        ((double)result.Metadata["speedKmh"]).Should().BeGreaterThan(500);
    }

    [Fact]
    public void DetectGpsAnomaly_WithReasonableSpeed_ShouldNotDetectAnomaly()
    {
        // Arrange - Vehicle moved 100 km in 1 hour (reasonable)
        var context = new GpsAnomalyContext
        {
            PreviousPosition = (48.8566, 2.3522), // Paris
            TimeSinceLastPosition = TimeSpan.FromHours(1)
        };

        // Act - Moved to Orléans (~100 km)
        var result = _detector.DetectGpsAnomaly(47.9028, 1.9086, context);

        // Assert
        result.IsAnomaly.Should().BeFalse();
    }

    [Fact]
    public void DetectGpsAnomaly_OutsideExpectedBounds_ShouldDetectAnomaly()
    {
        // Arrange - Expected to be in France
        var context = new GpsAnomalyContext
        {
            ExpectedBounds = (42, 51, -5, 10) // France bounds
        };

        // Act - Coordinates in Spain
        var result = _detector.DetectGpsAnomaly(40.4168, -3.7038, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.Medium);
        result.AnomalyType.Should().Be(AnomalyType.OutOfRange);
    }

    #endregion

    #region Time Series Anomaly Detection

    [Fact]
    public void DetectTimeSeriesAnomaly_WithNegativeDelay_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new TimeSeriesContext
        {
            MetricType = TimeSeriesMetricType.Delay
        };

        // Act
        var result = _detector.DetectTimeSeriesAnomaly(-10, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.Medium);
        result.Reason.Should().Contain("Negative delay");
    }

    [Fact]
    public void DetectTimeSeriesAnomaly_WithExcessiveDelay_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new TimeSeriesContext
        {
            MetricType = TimeSeriesMetricType.Delay
        };

        // Act - 7 hours delay
        var result = _detector.DetectTimeSeriesAnomaly(420, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.High);
        result.Reason.Should().Contain("Excessive delay");
    }

    [Fact]
    public void DetectTimeSeriesAnomaly_WithNegativePrice_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new TimeSeriesContext
        {
            MetricType = TimeSeriesMetricType.Price
        };

        // Act
        var result = _detector.DetectTimeSeriesAnomaly(-50, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.Critical);
        result.AnomalyType.Should().Be(AnomalyType.InvalidData);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(150)]
    public void DetectTimeSeriesAnomaly_WithInvalidAge_ShouldDetectAnomaly(double age)
    {
        // Arrange
        var context = new TimeSeriesContext
        {
            MetricType = TimeSeriesMetricType.PassengerAge
        };

        // Act
        var result = _detector.DetectTimeSeriesAnomaly(age, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Reason.Should().Contain("Invalid age");
    }

    [Fact]
    public void DetectTimeSeriesAnomaly_WithExcessiveUrbanDistance_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new TimeSeriesContext
        {
            MetricType = TimeSeriesMetricType.Distance,
            IsUrbanTransport = true
        };

        // Act - 1500 km for urban transport
        var result = _detector.DetectTimeSeriesAnomaly(1500, context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Reason.Should().Contain("urban transport distance");
    }

    #endregion

    #region Categorical Anomaly Detection

    [Fact]
    public void DetectCategoricalAnomaly_WithUnexpectedCategory_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new CategoricalAnomalyContext
        {
            ExpectedCategories = new HashSet<string> { "bus", "train", "metro" }
        };

        // Act
        var result = _detector.DetectCategoricalAnomaly("airplane", context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.Medium);
        result.Reason.Should().Contain("Unexpected category");
    }

    [Fact]
    public void DetectCategoricalAnomaly_WithExpectedCategory_ShouldNotDetectAnomaly()
    {
        // Arrange
        var context = new CategoricalAnomalyContext
        {
            ExpectedCategories = new HashSet<string> { "bus", "train", "metro" }
        };

        // Act
        var result = _detector.DetectCategoricalAnomaly("bus", context);

        // Assert
        result.IsAnomaly.Should().BeFalse();
    }

    [Fact]
    public void DetectCategoricalAnomaly_WithRareCategory_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new CategoricalAnomalyContext
        {
            HistoricalDistribution = new Dictionary<string, int>
            {
                ["bus"] = 1000,
                ["train"] = 800,
                ["metro"] = 500,
                ["rare"] = 5  // Only 0.2% of cases
            },
            RareThresholdPercentage = 1.0
        };

        // Act
        var result = _detector.DetectCategoricalAnomaly("rare", context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.Low);
        result.Reason.Should().Contain("Rare category");
    }

    [Fact]
    public void DetectCategoricalAnomaly_WithNovelCategory_ShouldDetectAnomaly()
    {
        // Arrange
        var context = new CategoricalAnomalyContext
        {
            HistoricalDistribution = new Dictionary<string, int>
            {
                ["bus"] = 1000,
                ["train"] = 800
            }
        };

        // Act
        var result = _detector.DetectCategoricalAnomaly("helicopter", context);

        // Assert
        result.IsAnomaly.Should().BeTrue();
        result.Severity.Should().Be(AnomalySeverity.Medium);
        result.AnomalyType.Should().Be(AnomalyType.Novel);
        result.Reason.Should().Contain("not seen in historical data");
    }

    #endregion
}
