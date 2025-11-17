using FluentAssertions;
using DataImport.Infrastructure.Parsers;
using DataImport.Domain.Entities;
using Xunit;

namespace DataImport.UnitTests.Parsers;

public class NetexParserTests
{
    private readonly NetexParser _parser;
    private readonly string _testDataPath;

    public NetexParserTests()
    {
        _parser = new NetexParser();
        _testDataPath = Path.Combine(AppContext.BaseDirectory, "TestData", "NeTEx");
    }

    [Fact]
    public async Task ParseNetexFeed_WithValidFile_ShouldReturnScheduledStopPoints()
    {
        // Arrange
        var netexFilePath = Path.Combine(_testDataPath, "valid", "idfm_lines.xml");

        // Act
        var feed = await _parser.ParseAsync(netexFilePath, CancellationToken.None);

        // Assert
        feed.Should().NotBeNull();
        feed.ScheduledStopPoints.Should().NotBeNullOrEmpty();

        var firstStop = feed.ScheduledStopPoints.First();
        firstStop.Id.Should().NotBeNullOrEmpty();
        firstStop.Name.Should().NotBeNullOrEmpty();
        firstStop.Location.Should().NotBeNull();
        firstStop.Location.Latitude.Should().BeInRange(-90, 90);
        firstStop.Location.Longitude.Should().BeInRange(-180, 180);
    }

    [Fact]
    public async Task ParseNetexFeed_WithValidFile_ShouldReturnLines()
    {
        // Arrange
        var netexFilePath = Path.Combine(_testDataPath, "valid", "idfm_lines.xml");

        // Act
        var feed = await _parser.ParseAsync(netexFilePath, CancellationToken.None);

        // Assert
        feed.Lines.Should().NotBeNullOrEmpty();

        var firstLine = feed.Lines.First();
        firstLine.Id.Should().NotBeNullOrEmpty();
        firstLine.Name.Should().NotBeNullOrEmpty();
        firstLine.PublicCode.Should().NotBeNullOrEmpty();
        firstLine.TransportMode.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseNetexFeed_WithValidFile_ShouldReturnRoutes()
    {
        // Arrange
        var netexFilePath = Path.Combine(_testDataPath, "valid", "idfm_lines.xml");

        // Act
        var feed = await _parser.ParseAsync(netexFilePath, CancellationToken.None);

        // Assert
        feed.Routes.Should().NotBeNullOrEmpty();

        var firstRoute = feed.Routes.First();
        firstRoute.Id.Should().NotBeNullOrEmpty();
        firstRoute.LineRef.Should().NotBeNullOrEmpty();
        firstRoute.DirectionType.Should().BeOneOf("inbound", "outbound");
    }

    [Fact]
    public async Task ParseNetexFeed_WithValidFile_ShouldReturnJourneyPatterns()
    {
        // Arrange
        var netexFilePath = Path.Combine(_testDataPath, "valid", "idfm_lines.xml");

        // Act
        var feed = await _parser.ParseAsync(netexFilePath, CancellationToken.None);

        // Assert
        feed.JourneyPatterns.Should().NotBeNullOrEmpty();

        var firstPattern = feed.JourneyPatterns.First();
        firstPattern.Id.Should().NotBeNullOrEmpty();
        firstPattern.RouteRef.Should().NotBeNullOrEmpty();
        firstPattern.PointsInSequence.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseNetexFeed_WithValidFile_ShouldReturnServiceJourneys()
    {
        // Arrange
        var netexFilePath = Path.Combine(_testDataPath, "valid", "idfm_timetables.xml");

        // Act
        var feed = await _parser.ParseAsync(netexFilePath, CancellationToken.None);

        // Assert
        feed.ServiceJourneys.Should().NotBeNullOrEmpty();

        var firstJourney = feed.ServiceJourneys.First();
        firstJourney.Id.Should().NotBeNullOrEmpty();
        firstJourney.JourneyPatternRef.Should().NotBeNullOrEmpty();
        firstJourney.DepartureTime.Should().NotBeNull();
    }

    [Fact]
    public async Task ParseNetexFeed_WithValidFile_ShouldReturnOperators()
    {
        // Arrange
        var netexFilePath = Path.Combine(_testDataPath, "valid", "idfm_common.xml");

        // Act
        var feed = await _parser.ParseAsync(netexFilePath, CancellationToken.None);

        // Assert
        feed.Operators.Should().NotBeNullOrEmpty();

        var firstOperator = feed.Operators.First();
        firstOperator.Id.Should().NotBeNullOrEmpty();
        firstOperator.Name.Should().NotBeNullOrEmpty();
        firstOperator.ContactDetails.Should().NotBeNull();
    }

    [Fact]
    public async Task ParseNetexFeed_WithNamespaces_ShouldHandleCorrectly()
    {
        // Arrange
        var netexFilePath = Path.Combine(_testDataPath, "valid", "idfm_with_namespaces.xml");

        // Act
        var feed = await _parser.ParseAsync(netexFilePath, CancellationToken.None);

        // Assert
        feed.Should().NotBeNull();
        feed.ScheduledStopPoints.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseNetexFeed_WithMalformedXml_ShouldThrowException()
    {
        // Arrange
        var malformedFilePath = Path.Combine(_testDataPath, "malformed", "netex_malformed.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseAsync(malformedFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<XmlException>()
            .WithMessage("*malformed*");
    }

    [Fact]
    public async Task ParseNetexFeed_WithInvalidSchema_ShouldThrowException()
    {
        // Arrange
        var invalidSchemaFilePath = Path.Combine(_testDataPath, "invalid", "netex_invalid_schema.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseAsync(invalidSchemaFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidDataException>()
            .WithMessage("*schema*");
    }

    [Fact]
    public async Task ParseNetexFeed_WithMissingRequiredElements_ShouldThrowException()
    {
        // Arrange
        var incompleteFilePath = Path.Combine(_testDataPath, "incomplete", "netex_incomplete.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseAsync(incompleteFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidDataException>()
            .WithMessage("*required element*");
    }

    [Fact]
    public async Task ParseNetexFeed_WithInvalidCoordinates_ShouldThrowException()
    {
        // Arrange
        var invalidCoordsFilePath = Path.Combine(_testDataPath, "invalid", "netex_invalid_coords.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseAsync(invalidCoordsFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithMessage("*coordinates*");
    }

    [Fact]
    public async Task ParseNetexFeed_WithInvalidTransportMode_ShouldThrowException()
    {
        // Arrange
        var invalidModeFilePath = Path.Combine(_testDataPath, "invalid", "netex_invalid_mode.xml");

        // Act
        Func<Task> act = async () => await _parser.ParseAsync(invalidModeFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*transport mode*");
    }

    [Fact]
    public async Task ParseLargeNetexFeed_ShouldCompleteWithinReasonableTime()
    {
        // Arrange
        var largeFilePath = Path.Combine(_testDataPath, "large", "idfm_complete_network.xml");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Act
        var feed = await _parser.ParseAsync(largeFilePath, CancellationToken.None);

        // Assert
        stopwatch.Stop();
        feed.ScheduledStopPoints.Should().HaveCountGreaterThan(1000);
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(30000); // Should parse large feed in < 30 seconds
    }

    [Fact]
    public async Task ParseNetexFeed_WithMultipleFrames_ShouldMergeCorrectly()
    {
        // Arrange
        var multiFrameFilePath = Path.Combine(_testDataPath, "valid", "idfm_multi_frame.xml");

        // Act
        var feed = await _parser.ParseAsync(multiFrameFilePath, CancellationToken.None);

        // Assert
        feed.Should().NotBeNull();
        feed.Lines.Should().NotBeNullOrEmpty();
        feed.ScheduledStopPoints.Should().NotBeNullOrEmpty();
        feed.ServiceJourneys.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseNetexFeed_WithVersionFrames_ShouldSelectLatestVersion()
    {
        // Arrange
        var versionedFilePath = Path.Combine(_testDataPath, "versioned", "netex_versioned.xml");

        // Act
        var feed = await _parser.ParseAsync(versionedFilePath, CancellationToken.None);

        // Assert
        feed.Should().NotBeNull();
        // Should use data from latest version frame
        feed.Lines.Should().NotBeNullOrEmpty();
        feed.Lines.First().Version.Should().Be("2");
    }

    [Fact]
    public async Task ParseNetexFeed_ShouldMaintainReferentialIntegrity()
    {
        // Arrange
        var completeFeedPath = Path.Combine(_testDataPath, "complete", "idfm_complete.xml");

        // Act
        var feed = await _parser.ParseAsync(completeFeedPath, CancellationToken.None);

        // Assert
        var lineIds = feed.Lines.Select(l => l.Id).ToHashSet();
        foreach (var route in feed.Routes)
        {
            lineIds.Should().Contain(route.LineRef,
                $"Route {route.Id} references non-existent line {route.LineRef}");
        }

        var routeIds = feed.Routes.Select(r => r.Id).ToHashSet();
        foreach (var pattern in feed.JourneyPatterns)
        {
            routeIds.Should().Contain(pattern.RouteRef,
                $"JourneyPattern {pattern.Id} references non-existent route {pattern.RouteRef}");
        }

        var stopIds = feed.ScheduledStopPoints.Select(s => s.Id).ToHashSet();
        foreach (var pattern in feed.JourneyPatterns)
        {
            foreach (var point in pattern.PointsInSequence)
            {
                stopIds.Should().Contain(point.ScheduledStopPointRef,
                    $"Point in pattern references non-existent stop {point.ScheduledStopPointRef}");
            }
        }
    }
}
