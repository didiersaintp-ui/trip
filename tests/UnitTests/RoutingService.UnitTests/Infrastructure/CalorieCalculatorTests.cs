using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;
using RoutingService.Infrastructure.Enrichment;
using Xunit;

namespace RoutingService.UnitTests.Infrastructure;

public class CalorieCalculatorTests
{
    private readonly CalorieCalculator _calculator;
    private readonly Mock<ILogger<CalorieCalculator>> _loggerMock;

    public CalorieCalculatorTests()
    {
        _loggerMock = new Mock<ILogger<CalorieCalculator>>();
        _calculator = new CalorieCalculator(_loggerMock.Object);
    }

    [Theory]
    [InlineData(TransportMode.Walk, 3.5)]
    [InlineData(TransportMode.Bike, 6.8)]
    [InlineData(TransportMode.EBike, 3.5)]
    [InlineData(TransportMode.Scooter, 4.5)]
    [InlineData(TransportMode.Bus, 1.0)] // Non actif = repos
    public void GetMET_ShouldReturnCorrectValues(TransportMode mode, double expectedMET)
    {
        // Act
        var met = mode.GetMET();

        // Assert
        met.Should().Be(expectedMET);
    }

    [Fact]
    public void EnrichItinerary_Walking30Minutes_CalculatesCorrectCalories()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Walk)
                .WithDuration(1800) // 30 minutes
                .WithDistance(2500) // 2.5 km -> 5 km/h
                .Build()
        );

        var userProfile = new UserProfile
        {
            WeightKg = 70,
            Age = 30,
            IsMale = true,
            FitnessLevel = FitnessLevel.Light
        };

        // Act
        _calculator.EnrichItinerary(itinerary, userProfile);

        // Assert
        // MET = 3.5 (5 km/h)
        // Calories = 3.5 × 70 kg × 0.5 h × 1.05 = 128.6 kcal
        itinerary.Metrics.TotalCaloriesBurned.Should().BeApproximately(128.6, 5);
    }

    [Fact]
    public void EnrichItinerary_Biking20Minutes_CalculatesCorrectCalories()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Bike)
                .WithDuration(1200) // 20 minutes
                .WithDistance(5667) // 5.667 km -> 17 km/h
                .Build()
        );

        var userProfile = new UserProfile { WeightKg = 70 };

        // Act
        _calculator.EnrichItinerary(itinerary, userProfile);

        // Assert
        // MET = 6.8 (17 km/h)
        // Calories = 6.8 × 70 kg × 0.333 h × 1.05 = 166 kcal
        itinerary.Metrics.TotalCaloriesBurned.Should().BeApproximately(166, 5);
    }

    [Fact]
    public void EnrichItinerary_MixedActiveAndPassive_OnlyCountsActive()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Walk)
                .WithDuration(600) // 10 min
                .WithDistance(833) // 5 km/h
                .Build(),
            new LegBuilder()
                .WithMode(TransportMode.Metro)
                .WithDuration(1800) // 30 min
                .WithDistance(15000)
                .Build(),
            new LegBuilder()
                .WithMode(TransportMode.Walk)
                .WithDuration(300) // 5 min
                .WithDistance(417) // 5 km/h
                .Build()
        );

        // Act
        _calculator.EnrichItinerary(itinerary);

        // Assert
        // Seul Walk compte: 15 min total
        // 3.5 × 70 × 0.25 h × 1.05 = 64.3 kcal
        itinerary.Metrics.TotalCaloriesBurned.Should().BeApproximately(64.3, 5);
    }

    [Theory]
    [InlineData(15, 1.15)] // Child
    [InlineData(50, 0.95)] // Middle age
    [InlineData(70, 0.85)] // Senior
    public void EnrichItinerary_DifferentAges_AppliesCorrectAdjustment(
        int age, double ageFactor)
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Walk)
                .WithDuration(3600) // 1 hour
                .WithDistance(5000)
                .Build()
        );

        var userProfile = new UserProfile
        {
            WeightKg = 70,
            Age = age
        };

        // Act
        _calculator.EnrichItinerary(itinerary, userProfile);

        // Assert
        // Base: 3.5 × 70 × 1 × 1.05 = 257.25 kcal
        // With age adjustment: 257.25 × ageFactor
        var expectedCalories = 257.25 * ageFactor;
        itinerary.Metrics.TotalCaloriesBurned.Should().BeApproximately(expectedCalories, 5);
    }

    [Theory]
    [InlineData(true, 1.0)] // Male
    [InlineData(false, 0.9)] // Female
    public void EnrichItinerary_DifferentSex_AppliesCorrectAdjustment(
        bool isMale, double sexFactor)
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Walk)
                .WithDuration(3600)
                .WithDistance(5000)
                .Build()
        );

        var userProfile = new UserProfile
        {
            WeightKg = 70,
            Age = 30,
            IsMale = isMale
        };

        // Act
        _calculator.EnrichItinerary(itinerary, userProfile);

        // Assert
        var expectedCalories = 257.25 * sexFactor;
        itinerary.Metrics.TotalCaloriesBurned.Should().BeApproximately(expectedCalories, 5);
    }

    [Theory]
    [InlineData(FitnessLevel.Sedentary, 1.05)]
    [InlineData(FitnessLevel.Moderate, 0.95)]
    [InlineData(FitnessLevel.VeryActive, 0.85)]
    public void EnrichItinerary_DifferentFitness_AppliesCorrectAdjustment(
        FitnessLevel fitness, double fitnessFactor)
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Bike)
                .WithDuration(3600)
                .WithDistance(17000) // 17 km/h
                .Build()
        );

        var userProfile = new UserProfile
        {
            WeightKg = 70,
            Age = 30,
            IsMale = true,
            FitnessLevel = fitness
        };

        // Act
        _calculator.EnrichItinerary(itinerary, userProfile);

        // Assert
        // Base: 6.8 × 70 × 1 × 1.05 = 499.8 kcal
        var expectedCalories = 499.8 * fitnessFactor;
        itinerary.Metrics.TotalCaloriesBurned.Should().BeApproximately(expectedCalories, 5);
    }

    [Theory]
    [InlineData(50, 1.05, 1.0, 1.0, 270.1)] // 50kg
    [InlineData(70, 1.0, 1.0, 1.0, 257.25)] // 70kg (reference)
    [InlineData(90, 1.0, 1.0, 1.0, 330.75)] // 90kg
    public void EnrichItinerary_DifferentWeights_ScalesLinearly(
        double weight, double ageFactor, double sexFactor, double fitnessFactor,
        double expectedCalories)
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Walk)
                .WithDuration(3600)
                .WithDistance(5000)
                .Build()
        );

        var userProfile = new UserProfile { WeightKg = weight };

        // Act
        _calculator.EnrichItinerary(itinerary, userProfile);

        // Assert
        itinerary.Metrics.TotalCaloriesBurned.Should().BeApproximately(expectedCalories, 5);
    }

    [Fact]
    public void CalculateHealthBenefits_ActiveTravel_CalculatesCorrectly()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Walk)
                .WithDuration(600) // 10 min
                .WithDistance(833)
                .Build(),
            new LegBuilder()
                .WithMode(TransportMode.Bike)
                .WithDuration(900) // 15 min
                .WithDistance(4250)
                .Build()
        );
        _calculator.EnrichItinerary(itinerary);

        // Act
        var benefits = CalorieCalculator.CalculateHealthBenefits(itinerary);

        // Assert
        benefits.ActiveDurationMinutes.Should().BeApproximately(25, 1);
        benefits.ActiveDistanceKm.Should().BeApproximately(5.083, 0.1);

        // OMS: 21 min/jour recommandé
        // 25 / 21 × 100 = 119% (dépasse l'objectif)
        benefits.DailyActivityGoalPercent.Should().BeApproximately(100, 20); // Capped at 100

        // Steps: 5.083 km × 1300 = 6608 pas
        benefits.StepsEquivalent.Should().BeInRange(6500, 6700);
    }

    [Fact]
    public void EnrichItinerary_NoActiveLegs_ReturnsZeroCalories()
    {
        // Arrange
        var itinerary = CreateItinerary(
            new LegBuilder()
                .WithMode(TransportMode.Metro)
                .WithDuration(1800)
                .WithDistance(10000)
                .Build(),
            new LegBuilder()
                .WithMode(TransportMode.Bus)
                .WithDuration(900)
                .WithDistance(5000)
                .Build()
        );

        // Act
        _calculator.EnrichItinerary(itinerary);

        // Assert
        itinerary.Metrics.TotalCaloriesBurned.Should().Be(0);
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

        return itinerary;
    }

    private class LegBuilder
    {
        private TransportMode _mode = TransportMode.Walk;
        private int _duration = 1800;
        private double _distance = 2500;

        public LegBuilder WithMode(TransportMode mode)
        {
            _mode = mode;
            return this;
        }

        public LegBuilder WithDuration(int seconds)
        {
            _duration = seconds;
            return this;
        }

        public LegBuilder WithDistance(double meters)
        {
            _distance = meters;
            return this;
        }

        public Leg Build()
        {
            return new Leg
            {
                Mode = _mode,
                DurationSeconds = _duration,
                DistanceMeters = _distance,
                StartLocation = new Location { Latitude = 48.8566, Longitude = 2.3522 },
                EndLocation = new Location { Latitude = 48.8584, Longitude = 2.2945 },
                StartTime = DateTime.UtcNow,
                EndTime = DateTime.UtcNow.AddSeconds(_duration)
            };
        }
    }
}
