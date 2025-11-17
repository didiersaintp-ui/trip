using FluentAssertions;
using DataImport.Infrastructure.Parsers;
using DataImport.Domain.Entities;
using Xunit;

namespace DataImport.UnitTests.Parsers;

public class GtfsParserTests
{
    private readonly GtfsParser _parser;
    private readonly string _testDataPath;

    public GtfsParserTests()
    {
        _parser = new GtfsParser();
        _testDataPath = Path.Combine(AppContext.BaseDirectory, "TestData", "GTFS");
    }

    [Fact]
    public async Task ParseAgency_WithValidFile_ShouldReturnAgencies()
    {
        // Arrange
        var agencyFilePath = Path.Combine(_testDataPath, "valid", "agency.txt");

        // Act
        var agencies = await _parser.ParseAgencyAsync(agencyFilePath, CancellationToken.None);

        // Assert
        agencies.Should().NotBeNullOrEmpty();
        agencies.Should().HaveCountGreaterThan(0);

        var firstAgency = agencies.First();
        firstAgency.AgencyId.Should().NotBeNullOrEmpty();
        firstAgency.AgencyName.Should().NotBeNullOrEmpty();
        firstAgency.AgencyUrl.Should().NotBeNullOrEmpty();
        firstAgency.AgencyTimezone.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseStops_WithValidFile_ShouldReturnStops()
    {
        // Arrange
        var stopsFilePath = Path.Combine(_testDataPath, "valid", "stops.txt");

        // Act
        var stops = await _parser.ParseStopsAsync(stopsFilePath, CancellationToken.None);

        // Assert
        stops.Should().NotBeNullOrEmpty();

        var firstStop = stops.First();
        firstStop.StopId.Should().NotBeNullOrEmpty();
        firstStop.StopName.Should().NotBeNullOrEmpty();
        firstStop.StopLat.Should().BeInRange(-90, 90);
        firstStop.StopLon.Should().BeInRange(-180, 180);
    }

    [Fact]
    public async Task ParseRoutes_WithValidFile_ShouldReturnRoutes()
    {
        // Arrange
        var routesFilePath = Path.Combine(_testDataPath, "valid", "routes.txt");

        // Act
        var routes = await _parser.ParseRoutesAsync(routesFilePath, CancellationToken.None);

        // Assert
        routes.Should().NotBeNullOrEmpty();

        var firstRoute = routes.First();
        firstRoute.RouteId.Should().NotBeNullOrEmpty();
        firstRoute.AgencyId.Should().NotBeNullOrEmpty();
        firstRoute.RouteShortName.Should().NotBeNullOrEmpty();
        firstRoute.RouteType.Should().BeInRange(0, 7); // Valid GTFS route types
    }

    [Fact]
    public async Task ParseTrips_WithValidFile_ShouldReturnTrips()
    {
        // Arrange
        var tripsFilePath = Path.Combine(_testDataPath, "valid", "trips.txt");

        // Act
        var trips = await _parser.ParseTripsAsync(tripsFilePath, CancellationToken.None);

        // Assert
        trips.Should().NotBeNullOrEmpty();

        var firstTrip = trips.First();
        firstTrip.TripId.Should().NotBeNullOrEmpty();
        firstTrip.RouteId.Should().NotBeNullOrEmpty();
        firstTrip.ServiceId.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ParseStopTimes_WithValidFile_ShouldReturnStopTimes()
    {
        // Arrange
        var stopTimesFilePath = Path.Combine(_testDataPath, "valid", "stop_times.txt");

        // Act
        var stopTimes = await _parser.ParseStopTimesAsync(stopTimesFilePath, CancellationToken.None);

        // Assert
        stopTimes.Should().NotBeNullOrEmpty();

        var firstStopTime = stopTimes.First();
        firstStopTime.TripId.Should().NotBeNullOrEmpty();
        firstStopTime.StopId.Should().NotBeNullOrEmpty();
        firstStopTime.StopSequence.Should().BeGreaterThan(0);
        firstStopTime.ArrivalTime.Should().NotBeNull();
        firstStopTime.DepartureTime.Should().NotBeNull();
    }

    [Fact]
    public async Task ParseCalendar_WithValidFile_ShouldReturnCalendars()
    {
        // Arrange
        var calendarFilePath = Path.Combine(_testDataPath, "valid", "calendar.txt");

        // Act
        var calendars = await _parser.ParseCalendarAsync(calendarFilePath, CancellationToken.None);

        // Assert
        calendars.Should().NotBeNullOrEmpty();

        var firstCalendar = calendars.First();
        firstCalendar.ServiceId.Should().NotBeNullOrEmpty();
        firstCalendar.StartDate.Should().BeBefore(firstCalendar.EndDate);
    }

    [Fact]
    public async Task ParseCalendarDates_WithValidFile_ShouldReturnCalendarDates()
    {
        // Arrange
        var calendarDatesFilePath = Path.Combine(_testDataPath, "valid", "calendar_dates.txt");

        // Act
        var calendarDates = await _parser.ParseCalendarDatesAsync(calendarDatesFilePath, CancellationToken.None);

        // Assert
        calendarDates.Should().NotBeNullOrEmpty();

        var firstDate = calendarDates.First();
        firstDate.ServiceId.Should().NotBeNullOrEmpty();
        firstDate.Date.Should().NotBe(default);
        firstDate.ExceptionType.Should().BeOneOf(1, 2); // 1 = added, 2 = removed
    }

    [Fact]
    public async Task ParseFareAttributes_WithValidFile_ShouldReturnFareAttributes()
    {
        // Arrange
        var fareAttributesFilePath = Path.Combine(_testDataPath, "valid", "fare_attributes.txt");

        // Act
        var fareAttributes = await _parser.ParseFareAttributesAsync(fareAttributesFilePath, CancellationToken.None);

        // Assert
        fareAttributes.Should().NotBeNullOrEmpty();

        var firstFare = fareAttributes.First();
        firstFare.FareId.Should().NotBeNullOrEmpty();
        firstFare.Price.Should().BeGreaterOrEqualTo(0);
        firstFare.CurrencyType.Should().NotBeNullOrEmpty();
        firstFare.PaymentMethod.Should().BeOneOf(0, 1);
    }

    [Fact]
    public async Task ParseShapes_WithValidFile_ShouldReturnShapes()
    {
        // Arrange
        var shapesFilePath = Path.Combine(_testDataPath, "valid", "shapes.txt");

        // Act
        var shapes = await _parser.ParseShapesAsync(shapesFilePath, CancellationToken.None);

        // Assert
        shapes.Should().NotBeNullOrEmpty();

        var firstShape = shapes.First();
        firstShape.ShapeId.Should().NotBeNullOrEmpty();
        firstShape.ShapePtLat.Should().BeInRange(-90, 90);
        firstShape.ShapePtLon.Should().BeInRange(-180, 180);
        firstShape.ShapePtSequence.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task ParseStops_WithMalformedFile_ShouldThrowException()
    {
        // Arrange
        var malformedFilePath = Path.Combine(_testDataPath, "malformed", "stops_malformed.txt");

        // Act
        Func<Task> act = async () => await _parser.ParseStopsAsync(malformedFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<FormatException>()
            .WithMessage("*malformed*");
    }

    [Fact]
    public async Task ParseStops_WithMissingRequiredFields_ShouldThrowException()
    {
        // Arrange
        var incompleteFilePath = Path.Combine(_testDataPath, "incomplete", "stops_incomplete.txt");

        // Act
        Func<Task> act = async () => await _parser.ParseStopsAsync(incompleteFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidDataException>()
            .WithMessage("*required field*");
    }

    [Fact]
    public async Task ParseStops_WithInvalidCoordinates_ShouldThrowException()
    {
        // Arrange
        var invalidCoordsFilePath = Path.Combine(_testDataPath, "invalid", "stops_invalid_coords.txt");

        // Act
        Func<Task> act = async () => await _parser.ParseStopsAsync(invalidCoordsFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithMessage("*coordinates*");
    }

    [Fact]
    public async Task ParseStopTimes_WithInvalidTimeFormat_ShouldThrowException()
    {
        // Arrange
        var invalidTimeFilePath = Path.Combine(_testDataPath, "invalid", "stop_times_invalid_time.txt");

        // Act
        Func<Task> act = async () => await _parser.ParseStopTimesAsync(invalidTimeFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<FormatException>()
            .WithMessage("*time format*");
    }

    [Fact]
    public async Task ParseRoutes_WithInvalidRouteType_ShouldThrowException()
    {
        // Arrange
        var invalidRouteTypeFilePath = Path.Combine(_testDataPath, "invalid", "routes_invalid_type.txt");

        // Act
        Func<Task> act = async () => await _parser.ParseRoutesAsync(invalidRouteTypeFilePath, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithMessage("*route type*");
    }

    [Fact]
    public async Task ParseLargeGtfsFeed_ShouldCompleteWithinReasonableTime()
    {
        // Arrange
        var largeStopsFilePath = Path.Combine(_testDataPath, "large", "stops_10000.txt");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Act
        var stops = await _parser.ParseStopsAsync(largeStopsFilePath, CancellationToken.None);

        // Assert
        stopwatch.Stop();
        stops.Should().HaveCount(10000);
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(5000); // Should parse 10k stops in < 5 seconds
    }

    [Fact]
    public async Task ParseGtfsFeed_WithUtf8BomEncoding_ShouldSucceed()
    {
        // Arrange
        var utf8BomFilePath = Path.Combine(_testDataPath, "encoding", "stops_utf8_bom.txt");

        // Act
        var stops = await _parser.ParseStopsAsync(utf8BomFilePath, CancellationToken.None);

        // Assert
        stops.Should().NotBeNullOrEmpty();
        stops.First().StopName.Should().NotStartWith("\uFEFF"); // BOM should be removed
    }

    [Fact]
    public async Task ParseGtfsFeed_WithSpecialCharacters_ShouldPreserveCharacters()
    {
        // Arrange
        var specialCharsFilePath = Path.Combine(_testDataPath, "special", "stops_special_chars.txt");

        // Act
        var stops = await _parser.ParseStopsAsync(specialCharsFilePath, CancellationToken.None);

        // Assert
        stops.Should().NotBeNullOrEmpty();

        var stopWithAccents = stops.FirstOrDefault(s => s.StopName.Contains("é"));
        stopWithAccents.Should().NotBeNull();

        var stopWithUmlaut = stops.FirstOrDefault(s => s.StopName.Contains("ü"));
        stopWithUmlaut.Should().NotBeNull();
    }

    [Fact]
    public async Task ParseEntireGtfsFeed_ShouldMaintainDataIntegrity()
    {
        // Arrange
        var feedPath = Path.Combine(_testDataPath, "complete");

        // Act
        var feed = await _parser.ParseCompleteFeedAsync(feedPath, CancellationToken.None);

        // Assert
        feed.Should().NotBeNull();
        feed.Agencies.Should().NotBeNullOrEmpty();
        feed.Stops.Should().NotBeNullOrEmpty();
        feed.Routes.Should().NotBeNullOrEmpty();
        feed.Trips.Should().NotBeNullOrEmpty();
        feed.StopTimes.Should().NotBeNullOrEmpty();

        // Verify referential integrity
        var routeIds = feed.Routes.Select(r => r.RouteId).ToHashSet();
        foreach (var trip in feed.Trips)
        {
            routeIds.Should().Contain(trip.RouteId, $"Trip {trip.TripId} references non-existent route {trip.RouteId}");
        }

        var stopIds = feed.Stops.Select(s => s.StopId).ToHashSet();
        foreach (var stopTime in feed.StopTimes)
        {
            stopIds.Should().Contain(stopTime.StopId, $"StopTime references non-existent stop {stopTime.StopId}");
        }
    }
}
