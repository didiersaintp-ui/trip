using FluentAssertions;
using DataImport.Infrastructure.Parsers;
using DataImport.Domain.Entities;
using Xunit;

namespace DataImport.UnitTests.Parsers;

public class SiriParserTests
{
    private readonly SiriParser _parser;
    private readonly string _testDataPath;

    public SiriParserTests()
    {
        _parser = new SiriParser();
        _testDataPath = Path.Combine(AppContext.BaseDirectory, "TestData", "SIRI");
    }

    [Fact]
    public async Task ParseStopMonitoring_WithValidXml_ShouldReturnMonitoredVehicleJourneys()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_stop_monitoring.xml");

        // Act
        var response = await _parser.ParseStopMonitoringAsync(siriFilePath, CancellationToken.None);

        // Assert
        response.Should().NotBeNull();
        response.MonitoredStopVisits.Should().NotBeNullOrEmpty();

        var firstVisit = response.MonitoredStopVisits.First();
        firstVisit.MonitoringRef.Should().NotBeNullOrEmpty();
        firstVisit.MonitoredVehicleJourney.Should().NotBeNull();
        firstVisit.MonitoredVehicleJourney.LineRef.Should().NotBeNullOrEmpty();
        firstVisit.MonitoredVehicleJourney.DirectionRef.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseVehicleMonitoring_WithValidXml_ShouldReturnVehicleActivities()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_vehicle_monitoring.xml");

        // Act
        var response = await _parser.ParseVehicleMonitoringAsync(siriFilePath, CancellationToken.None);

        // Assert
        response.Should().NotBeNull();
        response.VehicleActivities.Should().NotBeNullOrEmpty();

        var firstActivity = response.VehicleActivities.First();
        firstActivity.MonitoredVehicleJourney.Should().NotBeNull();
        firstActivity.MonitoredVehicleJourney.VehicleRef.Should().NotBeNullOrEmpty();
        firstActivity.MonitoredVehicleJourney.VehicleLocation.Should().NotBeNull();
        firstActivity.MonitoredVehicleJourney.VehicleLocation.Latitude.Should().BeInRange(-90, 90);
        firstActivity.MonitoredVehicleJourney.VehicleLocation.Longitude.Should().BeInRange(-180, 180);
    }

    [Fact]
    public async Task ParseGeneralMessage_WithValidXml_ShouldReturnMessages()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_general_message.xml");

        // Act
        var response = await _parser.ParseGeneralMessageAsync(siriFilePath, CancellationToken.None);

        // Assert
        response.Should().NotBeNull();
        response.GeneralMessages.Should().NotBeNullOrEmpty();

        var firstMessage = response.GeneralMessages.First();
        firstMessage.InfoMessageIdentifier.Should().NotBeNullOrEmpty();
        firstMessage.Content.Should().NotBeNull();
        firstMessage.Content.Message.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseSituationExchange_WithValidXml_ShouldReturnSituations()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_situation_exchange.xml");

        // Act
        var response = await _parser.ParseSituationExchangeAsync(siriFilePath, CancellationToken.None);

        // Assert
        response.Should().NotBeNull();
        response.Situations.Should().NotBeNullOrEmpty();

        var firstSituation = response.Situations.First();
        firstSituation.SituationNumber.Should().NotBeNullOrEmpty();
        firstSituation.Summary.Should().NotBeNullOrEmpty();
        firstSituation.ValidityPeriod.Should().NotBeNull();
    }

    [Fact]
    public async Task ParseStopMonitoring_WithRealTimeData_ShouldIncludeDelays()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_stop_monitoring_delayed.xml");

        // Act
        var response = await _parser.ParseStopMonitoringAsync(siriFilePath, CancellationToken.None);

        // Assert
        var delayedVisit = response.MonitoredStopVisits
            .FirstOrDefault(v => v.MonitoredVehicleJourney.Delay != null);

        delayedVisit.Should().NotBeNull();
        delayedVisit!.MonitoredVehicleJourney.Delay.Should().NotBe(TimeSpan.Zero);
        delayedVisit.MonitoredVehicleJourney.MonitoredCall.Should().NotBeNull();
        delayedVisit.MonitoredVehicleJourney.MonitoredCall.ExpectedDepartureTime.Should().NotBeNull();
    }

    [Fact]
    public async Task ParseStopMonitoring_WithCancellation_ShouldIndicateCancelled()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_stop_monitoring_cancelled.xml");

        // Act
        var response = await _parser.ParseStopMonitoringAsync(siriFilePath, CancellationToken.None);

        // Assert
        var cancelledVisit = response.MonitoredStopVisits
            .FirstOrDefault(v => v.MonitoredVehicleJourney.IsCancelled);

        cancelledVisit.Should().NotBeNull();
        cancelledVisit!.MonitoredVehicleJourney.IsCancelled.Should().BeTrue();
    }

    [Fact]
    public async Task ParseVehicleMonitoring_WithOccupancy_ShouldIncludeOccupancyData()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_vehicle_monitoring_occupancy.xml");

        // Act
        var response = await _parser.ParseVehicleMonitoringAsync(siriFilePath, CancellationToken.None);

        // Assert
        var activityWithOccupancy = response.VehicleActivities
            .FirstOrDefault(a => a.MonitoredVehicleJourney.Occupancy != null);

        activityWithOccupancy.Should().NotBeNull();
        activityWithOccupancy!.MonitoredVehicleJourney.Occupancy.Should().BeOneOf(
            "seatsAvailable", "standingAvailable", "full");
    }

    [Fact]
    public async Task ParseSiri_WithMalformedXml_ShouldThrowException()
    {
        // Arrange
        var malformedFilePath = Path.Combine(_testDataPath, "malformed", "siri_malformed.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseStopMonitoringAsync(malformedFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<XmlException>()
            .WithMessage("*malformed*");
    }

    [Fact]
    public async Task ParseSiri_WithInvalidCoordinates_ShouldThrowException()
    {
        // Arrange
        var invalidCoordsFilePath = Path.Combine(_testDataPath, "invalid", "siri_invalid_coords.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseVehicleMonitoringAsync(invalidCoordsFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithMessage("*coordinates*");
    }

    [Fact]
    public async Task ParseSiri_WithInvalidTimestamp_ShouldThrowException()
    {
        // Arrange
        var invalidTimestampFilePath = Path.Combine(_testDataPath, "invalid", "siri_invalid_timestamp.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseStopMonitoringAsync(invalidTimestampFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<FormatException>()
            .WithMessage("*timestamp*");
    }

    [Fact]
    public async Task ParseSiri_WithMissingRequiredFields_ShouldThrowException()
    {
        // Arrange
        var incompleteFilePath = Path.Combine(_testDataPath, "incomplete", "siri_incomplete.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseStopMonitoringAsync(incompleteFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidDataException>()
            .WithMessage("*required field*");
    }

    [Fact]
    public async Task ParseSiri_WithNamespaces_ShouldHandleCorrectly()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_with_namespaces.xml");

        // Act
        var response = await _parser.ParseStopMonitoringAsync(siriFilePath, CancellationToken.None);

        // Assert
        response.Should().NotBeNull();
        response.MonitoredStopVisits.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseSiri_WithMultipleLanguages_ShouldHandleLocalization()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "localized", "siri_multilingual.xml");

        // Act
        var response = await _parser.ParseGeneralMessageAsync(siriFilePath, CancellationToken.None);

        // Assert
        var messageWithMultipleLanguages = response.GeneralMessages
            .FirstOrDefault(m => m.Content.Translations != null && m.Content.Translations.Any());

        messageWithMultipleLanguages.Should().NotBeNull();
        messageWithMultipleLanguages!.Content.Translations.Should().ContainKey("fr");
        messageWithMultipleLanguages.Content.Translations.Should().ContainKey("en");
    }

    [Fact]
    public async Task ParseLargeSiriFeed_ShouldCompleteWithinReasonableTime()
    {
        // Arrange
        var largeFilePath = Path.Combine(_testDataPath, "large", "siri_1000_vehicles.xml");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Act
        var response = await _parser.ParseVehicleMonitoringAsync(largeFilePath, CancellationToken.None);

        // Assert
        stopwatch.Stop();
        response.VehicleActivities.Should().HaveCount(1000);
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(10000); // Should parse 1000 vehicles in < 10 seconds
    }

    [Fact]
    public async Task ParseSiri_WithProducerRef_ShouldExtractMetadata()
    {
        // Arrange
        var siriFilePath = Path.Combine(_testDataPath, "valid", "siri_with_metadata.xml");

        // Act
        var response = await _parser.ParseStopMonitoringAsync(siriFilePath, CancellationToken.None);

        // Assert
        response.ProducerRef.Should().NotBeNullOrEmpty();
        response.ResponseTimestamp.Should().NotBe(default);
    }

    [Fact]
    public async Task ParseSiri_ShouldHandleEmptyResponse()
    {
        // Arrange
        var emptyFilePath = Path.Combine(_testDataPath, "valid", "siri_empty_response.xml");

        // Act
        var response = await _parser.ParseStopMonitoringAsync(emptyFilePath, CancellationToken.None);

        // Assert
        response.Should().NotBeNull();
        response.MonitoredStopVisits.Should().BeEmpty();
    }
}
