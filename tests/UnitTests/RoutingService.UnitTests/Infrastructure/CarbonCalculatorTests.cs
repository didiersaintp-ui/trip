using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;
using RoutingService.Infrastructure.Enrichment;
using Xunit;

namespace RoutingService.UnitTests.Infrastructure;

public class CarbonCalculatorTests
{
    private readonly CarbonCalculator _calculator;
    private readonly Mock<ILogger<CarbonCalculator>> _loggerMock;

    public CarbonCalculatorTests()
    {
        _loggerMock = new Mock<ILogger<CarbonCalculator>>();
        _calculator = new CarbonCalculator(_loggerMock.Object);
    }

    [Theory]
    [InlineData(TransportMode.Walk, 0.0)]
    [InlineData(TransportMode.Bike, 0.0)]
    [InlineData(TransportMode.EBike, 2.5)]
    [InlineData(TransportMode.Bus, 68.0)]
    [InlineData(TransportMode.Metro, 4.0)]
    [InlineData(TransportMode.HighSpeedTrain, 3.2)]
    [InlineData(TransportMode.Car, 218.0)]
    [InlineData(TransportMode.Carpool2, 109.0)]
    public void GetCarbonEmissionPerKm_ShouldReturnCorrectADEMEValues(
        TransportMode mode, double expectedEmission)
    {
        // Act
        var emission = mode.GetCarbonEmissionPerKm();

        // Assert
        emission.Should().Be(expectedEmission);
    }

    [Fact]
    public void EnrichItinerary_SingleLeg_CalculatesCorrectly()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Bus)
                .WithDistance(10000) // 10 km
                .Build()
        );

        // Act
        _calculator.EnrichItinerary(itinerary);

        // Assert
        // Bus: 68 g/km × 10 km = 680g
        // Avec ajustement taux occupation (0.85): 680 / 0.85 = 800g
        itinerary.Metrics.TotalCarbonGrams.Should().BeApproximately(800, 1);
    }

    [Fact]
    public void EnrichItinerary_MultipleLegs_SumsCorrectly()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder().WithMode(TransportMode.Walk).WithDistance(500).Build(),
            new LegBuilder().WithMode(TransportMode.Metro).WithDistance(5000).Build(),
            new LegBuilder().WithMode(TransportMode.Walk).WithDistance(300).Build()
        );

        // Act
        _calculator.EnrichItinerary(itinerary);

        // Assert
        // Walk: 0g, Metro: 4 g/km × 5 km / 1.2 = 16.67g, Walk: 0g
        itinerary.Metrics.TotalCarbonGrams.Should().BeApproximately(16.67, 1);
    }

    [Fact]
    public void EnrichItinerary_WithCrowdingLevel_AppliesAdjustment()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Bus)
                .WithDistance(10000) // 10 km
                .WithTransit(new TransitInfo
                {
                    LineName = "Bus 42",
                    DepartureStop = "A",
                    ArrivalStop = "B",
                    CrowdingLevel = 80 // 80% rempli
                })
                .Build()
        );

        // Act
        _calculator.EnrichItinerary(itinerary);

        // Assert
        // Bus bien rempli (>70%): facteur 0.8
        // 68 g/km × 10 km / 0.85 (occupation) × 0.8 (crowding) = 640g
        itinerary.Metrics.TotalCarbonGrams.Should().BeApproximately(640, 10);
    }

    [Fact]
    public void EnrichItinerary_ElectricScooter_IncludesAmortization()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.EScooter)
                .WithDistance(2000) // 2 km
                .Build()
        );

        // Act
        _calculator.EnrichItinerary(itinerary);

        // Assert
        // 20 g/km × 2 km = 40g (base)
        // + 3 g/km × 2 km = 6g (amortissement)
        // Total = 46g
        itinerary.Metrics.TotalCarbonGrams.Should().BeApproximately(46, 1);
    }

    [Fact]
    public void CompareWithBaseline_CalculatesCorrectSavings()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.HighSpeedTrain)
                .WithDistance(450000) // 450 km (Paris-Lyon)
                .Build()
        );
        _calculator.EnrichItinerary(itinerary);

        // Act
        var comparison = CarbonCalculator.CompareWithBaseline(itinerary);

        // Assert
        // TGV: 3.2 g/km × 450 km = 1440g = 1.44 kg
        comparison.ItineraryEmissions.Should().BeApproximately(1440, 10);

        // Car: 218 g/km × 450 km = 98100g = 98.1 kg
        comparison.CarEmissions.Should().BeApproximately(98100, 10);

        // Savings: 98.1 - 1.44 = 96.66 kg
        comparison.SavingsGrams.Should().BeApproximately(96660, 100);

        // Savings %: 96.66 / 98.1 × 100 = 98.5%
        comparison.SavingsPercent.Should().BeApproximately(98.5, 1);

        // Tree equivalent: 96660 / 25000 = 3.87 arbres/an
        comparison.TreeEquivalent.Should().BeApproximately(3.87, 0.1);
    }

    [Theory]
    [InlineData(TransportMode.Walk, 1000, 0)]
    [InlineData(TransportMode.Bike, 5000, 0)]
    [InlineData(TransportMode.EBike, 10000, 35)] // 2.5 g/km × 10 + 1 g/km × 10 amortization
    [InlineData(TransportMode.Metro, 10000, 33.33)] // 4 g/km × 10 / 1.2 occupation
    [InlineData(TransportMode.HighSpeedTrain, 100000, 355.56)] // 3.2 g/km × 100 / 0.9
    public void EnrichItinerary_VariousModes_ProducesExpectedEmissions(
        TransportMode mode, double distanceMeters, double expectedEmissions)
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(mode)
                .WithDistance(distanceMeters)
                .Build()
        );

        // Act
        _calculator.EnrichItinerary(itinerary);

        // Assert
        itinerary.Metrics.TotalCarbonGrams.Should().BeApproximately(expectedEmissions, 5);
    }

    [Fact]
    public void EnrichItinerary_ZeroDistance_ShouldNotThrow()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Bus)
                .WithDistance(0)
                .Build()
        );

        // Act
        Action act = () => _calculator.EnrichItinerary(itinerary);

        // Assert
        act.Should().NotThrow();
        itinerary.Metrics.TotalCarbonGrams.Should().Be(0);
    }

    // Helper methods
    private Itinerary CreateItinerary(params Leg[] legs)
    {
        var itinerary = new Itinerary
        {
            Origin = new Location { Latitude = 48.8566, Longitude = 2.3522 },
            Destination = new Location { Latitude = 48.8584, Longitude = 2.2945 },
            DepartureTime = DateTime.UtcNow,
            ArrivalTime = DateTime.UtcNow.AddHours(1),
            Legs = legs.ToList()
        };

        itinerary.TotalDistanceMeters = legs.Sum(l => l.DistanceMeters);
        return itinerary;
    }

    private class LegBuilder
    {
        private TransportMode _mode = TransportMode.Walk;
        private double _distance = 1000;
        private TransitInfo? _transit;

        public LegBuilder WithMode(TransportMode mode)
        {
            _mode = mode;
            return this;
        }

        public LegBuilder WithDistance(double meters)
        {
            _distance = meters;
            return this;
        }

        public LegBuilder WithTransit(TransitInfo transit)
        {
            _transit = transit;
            return this;
        }

        public Leg Build()
        {
            return new Leg
            {
                Mode = _mode,
                DistanceMeters = _distance,
                StartLocation = new Location { Latitude = 48.8566, Longitude = 2.3522 },
                EndLocation = new Location { Latitude = 48.8584, Longitude = 2.2945 },
                StartTime = DateTime.UtcNow,
                EndTime = DateTime.UtcNow.AddMinutes(30),
                DurationSeconds = 1800,
                Transit = _transit
            };
        }
    }
}
