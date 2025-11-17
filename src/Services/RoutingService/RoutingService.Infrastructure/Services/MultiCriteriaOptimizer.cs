using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.Services;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Services;

public class MultiCriteriaOptimizer : IMultiCriteriaOptimizer
{
    private readonly ILogger<MultiCriteriaOptimizer> _logger;

    public MultiCriteriaOptimizer(ILogger<MultiCriteriaOptimizer> logger)
    {
        _logger = logger;
    }

    public double CalculateScore(Itinerary itinerary, OptimizationWeights weights)
    {
        weights.Validate();

        // Get all criteria scores (normalized 0-100)
        var scores = itinerary.Metrics.DetailedScores;

        // Calculate weighted score
        var score = weights.Time * scores.TimeScore +
                   weights.Cost * scores.CostScore +
                   weights.Carbon * scores.CarbonScore +
                   weights.Comfort * scores.ComfortScore +
                   weights.Calories * scores.CaloriesScore;

        _logger.LogDebug(
            "Calculated score {Score:F2} for itinerary {Id} (Time:{TimeScore:F1}, Cost:{CostScore:F1}, Carbon:{CarbonScore:F1}, Comfort:{ComfortScore:F1}, Calories:{CaloriesScore:F1})",
            score, itinerary.Id, scores.TimeScore, scores.CostScore, scores.CarbonScore, scores.ComfortScore, scores.CaloriesScore);

        return score;
    }

    public IEnumerable<Itinerary> RankItineraries(
        IEnumerable<Itinerary> itineraries,
        OptimizationProfile profile,
        OptimizationWeights? customWeights = null)
    {
        var itinerariesList = itineraries.ToList();

        if (!itinerariesList.Any())
        {
            return itinerariesList;
        }

        // Calculate detailed scores for all itineraries (for normalization)
        foreach (var itinerary in itinerariesList)
        {
            itinerary.Metrics.DetailedScores = CalculateDetailedScores(itinerary, itinerariesList);
        }

        // Get weights for the profile
        var weights = customWeights ?? OptimizationWeights.FromProfile(profile);
        weights.Validate();

        // Calculate overall score for each itinerary
        foreach (var itinerary in itinerariesList)
        {
            itinerary.OverallScore = CalculateScore(itinerary, weights);
        }

        // Sort by score (descending - higher is better)
        return itinerariesList.OrderByDescending(i => i.OverallScore);
    }

    public CriteriaScores CalculateDetailedScores(
        Itinerary itinerary,
        IEnumerable<Itinerary> allItineraries)
    {
        var itinerariesList = allItineraries.ToList();

        // Time score (lower time = higher score)
        var minTime = itinerariesList.Min(i => i.TotalDurationSeconds);
        var maxTime = itinerariesList.Max(i => i.TotalDurationSeconds);
        var timeScore = NormalizeInverse(itinerary.TotalDurationSeconds, minTime, maxTime);

        // Cost score (lower cost = higher score)
        var minCost = itinerariesList.Min(i => (double)i.Metrics.TotalCost);
        var maxCost = itinerariesList.Max(i => (double)i.Metrics.TotalCost);
        var costScore = NormalizeInverse((double)itinerary.Metrics.TotalCost, minCost, maxCost);

        // Carbon score (lower carbon = higher score)
        var minCarbon = itinerariesList.Min(i => i.Metrics.TotalCarbonGrams);
        var maxCarbon = itinerariesList.Max(i => i.Metrics.TotalCarbonGrams);
        var carbonScore = NormalizeInverse(itinerary.Metrics.TotalCarbonGrams, minCarbon, maxCarbon);

        // Comfort score (already 0-100)
        var comfortScore = itinerary.Metrics.ComfortScore;

        // Calories score (higher calories = higher score for "Healthiest" profile)
        var minCalories = itinerariesList.Min(i => i.Metrics.TotalCaloriesBurned);
        var maxCalories = itinerariesList.Max(i => i.Metrics.TotalCaloriesBurned);
        var caloriesScore = Normalize(itinerary.Metrics.TotalCaloriesBurned, minCalories, maxCalories);

        return new CriteriaScores
        {
            TimeScore = timeScore,
            CostScore = costScore,
            CarbonScore = carbonScore,
            ComfortScore = comfortScore,
            CaloriesScore = caloriesScore
        };
    }

    /// <summary>
    /// Normalise une valeur entre 0 et 100 (plus élevé = meilleur)
    /// </summary>
    private static double Normalize(double value, double min, double max)
    {
        if (Math.Abs(max - min) < 0.001)
        {
            return 50.0; // All values are equal
        }

        return ((value - min) / (max - min)) * 100.0;
    }

    /// <summary>
    /// Normalise une valeur entre 0 et 100 de manière inverse (plus bas = meilleur)
    /// </summary>
    private static double NormalizeInverse(double value, double min, double max)
    {
        if (Math.Abs(max - min) < 0.001)
        {
            return 50.0; // All values are equal
        }

        return ((max - value) / (max - min)) * 100.0;
    }
}
