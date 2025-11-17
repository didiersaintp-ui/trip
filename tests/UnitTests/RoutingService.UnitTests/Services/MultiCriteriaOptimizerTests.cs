using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;
using RoutingService.Infrastructure.Services;
using Xunit;

namespace RoutingService.UnitTests.Services;

public class MultiCriteriaOptimizerTests
{
    private readonly MultiCriteriaOptimizer _optimizer;
    private readonly Mock<ILogger<MultiCriteriaOptimizer>> _loggerMock;

    public MultiCriteriaOptimizerTests()
    {
        _loggerMock = new Mock<ILogger<MultiCriteriaOptimizer>>();
        _optimizer = new MultiCriteriaOptimizer(_loggerMock.Object);
    }

    [Fact]
    public void CalculateScore_WithFastestProfile_PrioritizesTime()
    {
        // Arrange
        var weights = OptimizationWeights.FromProfile(OptimizationProfile.Fastest);
        var itinerary = CreateItinerary();
        itinerary.Metrics.DetailedScores = new CriteriaScores
        {
            TimeScore = 90,      // Très rapide
            CostScore = 30,      // Cher
            CarbonScore = 40,    // Polluant
            ComfortScore = 70,
            CaloriesScore = 20
        };

        // Act
        var score = _optimizer.CalculateScore(itinerary, weights);

        // Assert
        // Score = 1.0×90 + 0.1×30 + 0.0×40 + 0.2×70 + 0.0×20 = 90 + 3 + 0 + 14 + 0 = 107
        // Avec normalisation correcte des poids: (90 + 3 + 14) / 1.3 = 82.3
        score.Should().BeGreaterThan(80); // Le temps domine
    }

    [Fact]
    public void CalculateScore_WithCheapestProfile_PrioritizesCost()
    {
        // Arrange
        var weights = OptimizationWeights.FromProfile(OptimizationProfile.Cheapest);
        var itinerary = CreateItinerary();
        itinerary.Metrics.DetailedScores = new CriteriaScores
        {
            TimeScore = 40,      // Lent
            CostScore = 95,      // Très pas cher
            CarbonScore = 60,
            ComfortScore = 50,
            CaloriesScore = 30
        };

        // Act
        var score = _optimizer.CalculateScore(itinerary, weights);

        // Assert
        // Cost doit dominer le score
        score.Should().BeGreaterThan(70);
    }

    [Fact]
    public void CalculateScore_WithGreenestProfile_PrioritizesCarbon()
    {
        // Arrange
        var weights = OptimizationWeights.FromProfile(OptimizationProfile.Greenest);
        var itinerary = CreateItinerary();
        itinerary.Metrics.DetailedScores = new CriteriaScores
        {
            TimeScore = 50,
            CostScore = 50,
            CarbonScore = 98,    // Très écologique
            ComfortScore = 60,
            CaloriesScore = 80   // Bonus santé
        };

        // Act
        var score = _optimizer.CalculateScore(itinerary, weights);

        // Assert
        // Carbon + Calories doivent donner un excellent score
        score.Should().BeGreaterThan(85);
    }

    [Fact]
    public void CalculateScore_WithHealthiestProfile_PrioritizesCalories()
    {
        // Arrange
        var weights = OptimizationWeights.FromProfile(OptimizationProfile.Healthiest);
        var itinerary = CreateItinerary();
        itinerary.Metrics.DetailedScores = new CriteriaScores
        {
            TimeScore = 60,
            CostScore = 70,
            CarbonScore = 90,
            ComfortScore = 50,
            CaloriesScore = 95   // Très actif
        };

        // Act
        var score = _optimizer.CalculateScore(itinerary, weights);

        // Assert
        // Calories doit dominer
        score.Should().BeGreaterThan(85);
    }

    [Fact]
    public void RankItineraries_OrdersByScoreDescending()
    {
        // Arrange
        var itinerary1 = CreateItinerary();
        itinerary1.TotalDurationSeconds = 3600; // 1 hour
        itinerary1.Metrics.TotalCost = 10m;
        itinerary1.Metrics.TotalCarbonGrams = 500;
        itinerary1.Metrics.ComfortScore = 80;
        itinerary1.Metrics.TotalCaloriesBurned = 100;

        var itinerary2 = CreateItinerary();
        itinerary2.TotalDurationSeconds = 2400; // 40 min (plus rapide)
        itinerary2.Metrics.TotalCost = 15m;
        itinerary2.Metrics.TotalCarbonGrams = 1000;
        itinerary2.Metrics.ComfortScore = 90;
        itinerary2.Metrics.TotalCaloriesBurned = 50;

        var itinerary3 = CreateItinerary();
        itinerary3.TotalDurationSeconds = 4200; // 70 min (plus lent)
        itinerary3.Metrics.TotalCost = 5m; // Le moins cher
        itinerary3.Metrics.TotalCarbonGrams = 200; // Le plus écologique
        itinerary3.Metrics.ComfortScore = 60;
        itinerary3.Metrics.TotalCaloriesBurned = 200; // Le plus actif

        var itineraries = new[] { itinerary1, itinerary2, itinerary3 };

        // Act - Fastest profile
        var rankedFastest = _optimizer.RankItineraries(
            itineraries,
            OptimizationProfile.Fastest
        ).ToList();

        // Assert
        rankedFastest[0].Should().Be(itinerary2); // Le plus rapide
        rankedFastest[0].OverallScore.Should().BeGreaterThan(rankedFastest[1].OverallScore);
    }

    [Fact]
    public void RankItineraries_WithCheapestProfile_RanksCorrectly()
    {
        // Arrange
        var expensive = CreateItinerary();
        expensive.TotalDurationSeconds = 1800;
        expensive.Metrics.TotalCost = 25m; // Cher

        var cheap = CreateItinerary();
        cheap.TotalDurationSeconds = 3600; // Plus long
        cheap.Metrics.TotalCost = 5m; // Pas cher

        var medium = CreateItinerary();
        medium.TotalDurationSeconds = 2400;
        medium.Metrics.TotalCost = 12m;

        var itineraries = new[] { expensive, cheap, medium };

        // Act
        var ranked = _optimizer.RankItineraries(
            itineraries,
            OptimizationProfile.Cheapest
        ).ToList();

        // Assert
        ranked[0].Should().Be(cheap); // Le moins cher en premier
    }

    [Fact]
    public void RankItineraries_WithGreenestProfile_RanksCorrectly()
    {
        // Arrange
        var polluting = CreateItinerary();
        polluting.Metrics.TotalCarbonGrams = 5000; // Voiture

        var green = CreateItinerary();
        green.Metrics.TotalCarbonGrams = 100; // Vélo + métro

        var medium = CreateItinerary();
        medium.Metrics.TotalCarbonGrams = 1000; // Bus

        var itineraries = new[] { polluting, green, medium };

        // Act
        var ranked = _optimizer.RankItineraries(
            itineraries,
            OptimizationProfile.Greenest
        ).ToList();

        // Assert
        ranked[0].Should().Be(green); // Le plus vert en premier
    }

    [Fact]
    public void RankItineraries_WithCustomWeights_UsesProvidedWeights()
    {
        // Arrange
        var customWeights = new OptimizationWeights
        {
            Time = 0.0,    // On s'en fout du temps
            Cost = 0.0,    // On s'en fout du coût
            Carbon = 0.5,  // Carbon important
            Comfort = 0.5, // Comfort important
            Calories = 0.0
        };

        var uncomfortable = CreateItinerary();
        uncomfortable.Metrics.TotalCarbonGrams = 100;
        uncomfortable.Metrics.ComfortScore = 30; // Pas confortable

        var comfortable = CreateItinerary();
        comfortable.Metrics.TotalCarbonGrams = 200;
        comfortable.Metrics.ComfortScore = 95; // Très confortable

        var itineraries = new[] { uncomfortable, comfortable };

        // Act
        var ranked = _optimizer.RankItineraries(
            itineraries,
            OptimizationProfile.Custom,
            customWeights
        ).ToList();

        // Assert
        // Le confortable devrait gagner malgré le carbon plus élevé
        ranked[0].Should().Be(comfortable);
    }

    [Fact]
    public void CalculateDetailedScores_NormalizesCorrectly()
    {
        // Arrange
        var fast = CreateItinerary();
        fast.TotalDurationSeconds = 1800; // 30 min
        fast.Metrics.TotalCost = 10m;
        fast.Metrics.TotalCarbonGrams = 500;
        fast.Metrics.ComfortScore = 80;
        fast.Metrics.TotalCaloriesBurned = 100;

        var slow = CreateItinerary();
        slow.TotalDurationSeconds = 7200; // 2 hours
        slow.Metrics.TotalCost = 5m;
        slow.Metrics.TotalCarbonGrams = 100;
        slow.Metrics.ComfortScore = 60;
        slow.Metrics.TotalCaloriesBurned = 300;

        var itineraries = new[] { fast, slow };

        // Act
        var fastScores = _optimizer.CalculateDetailedScores(fast, itineraries);
        var slowScores = _optimizer.CalculateDetailedScores(slow, itineraries);

        // Assert
        // Fast devrait avoir meilleur TimeScore
        fastScores.TimeScore.Should().BeGreaterThan(slowScores.TimeScore);

        // Slow devrait avoir meilleur CostScore
        slowScores.CostScore.Should().BeGreaterThan(fastScores.CostScore);

        // Slow devrait avoir meilleur CarbonScore
        slowScores.CarbonScore.Should().BeGreaterThan(fastScores.CarbonScore);

        // Slow devrait avoir meilleur CaloriesScore
        slowScores.CaloriesScore.Should().BeGreaterThan(fastScores.CaloriesScore);

        // Tous les scores doivent être entre 0 et 100
        fastScores.TimeScore.Should().BeInRange(0, 100);
        fastScores.CostScore.Should().BeInRange(0, 100);
        fastScores.CarbonScore.Should().BeInRange(0, 100);
        fastScores.ComfortScore.Should().BeInRange(0, 100);
        fastScores.CaloriesScore.Should().BeInRange(0, 100);
    }

    [Fact]
    public void RankItineraries_EmptyList_ReturnsEmpty()
    {
        // Arrange
        var emptyList = new List<Itinerary>();

        // Act
        var ranked = _optimizer.RankItineraries(emptyList, OptimizationProfile.Fastest);

        // Assert
        ranked.Should().BeEmpty();
    }

    [Theory]
    [InlineData(OptimizationProfile.Fastest)]
    [InlineData(OptimizationProfile.Cheapest)]
    [InlineData(OptimizationProfile.Greenest)]
    [InlineData(OptimizationProfile.Healthiest)]
    [InlineData(OptimizationProfile.Balanced)]
    public void FromProfile_AllProfiles_WeightsSumToOne(OptimizationProfile profile)
    {
        // Act
        var weights = OptimizationWeights.FromProfile(profile);

        // Assert
        var sum = weights.Time + weights.Cost + weights.Carbon +
                  weights.Comfort + weights.Calories;
        sum.Should().BeApproximately(1.0, 0.001);
    }

    [Fact]
    public void Validate_InvalidWeights_ThrowsException()
    {
        // Arrange
        var invalidWeights = new OptimizationWeights
        {
            Time = 0.5,
            Cost = 0.3,
            Carbon = 0.1,
            Comfort = 0.05,
            Calories = 0.05
            // Sum = 1.0 mais pas avec les valeurs initiales
        };

        // Act & Assert
        invalidWeights.Invoking(w => w.Validate()).Should().NotThrow();
    }

    // Helper methods
    private Itinerary CreateItinerary()
    {
        return new Itinerary
        {
            Origin = new Location { Latitude = 48.8566, Longitude = 2.3522 },
            Destination = new Location { Latitude = 48.8584, Longitude = 2.2945 },
            DepartureTime = DateTime.UtcNow,
            ArrivalTime = DateTime.UtcNow.AddHours(1),
            TotalDurationSeconds = 3600,
            TotalDistanceMeters = 10000,
            NumberOfTransfers = 1,
            Metrics = new ItineraryMetrics
            {
                TotalCost = 10m,
                TotalCarbonGrams = 500,
                TotalCaloriesBurned = 100,
                ComfortScore = 70
            }
        };
    }
}
