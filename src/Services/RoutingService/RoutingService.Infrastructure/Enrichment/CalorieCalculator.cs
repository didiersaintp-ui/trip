using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Calcule les calories brûlées pour un itinéraire avec formules MET scientifiques
/// Source: Compendium of Physical Activities (Ainsworth et al.)
/// Formule: Calories = MET × Poids(kg) × Durée(h) × 1.05
/// </summary>
public class CalorieCalculator
{
    private readonly ILogger<CalorieCalculator> _logger;

    // Poids par défaut (adulte moyen)
    private const double DefaultWeightKg = 70.0;

    // Ajustements métaboliques par âge (métabolisme de base diminue avec l'âge)
    private static readonly Dictionary<AgeGroup, double> AgeAdjustments = new()
    {
        { AgeGroup.Child, 1.15 },      // Métabolisme plus élevé
        { AgeGroup.Teen, 1.10 },
        { AgeGroup.Adult, 1.0 },       // Référence
        { AgeGroup.MiddleAge, 0.95 },  // Métabolisme commence à ralentir
        { AgeGroup.Senior, 0.85 }      // Métabolisme plus lent
    };

    // Ajustements par sexe (métabolisme basal)
    private const double MaleFactor = 1.0;
    private const double FemaleFactor = 0.90;  // Métabolisme basal légèrement inférieur

    // Ajustements par condition physique
    private static readonly Dictionary<FitnessLevel, double> FitnessAdjustments = new()
    {
        { FitnessLevel.Sedentary, 1.05 },      // Moins efficace = plus de calories
        { FitnessLevel.Light, 1.0 },           // Référence
        { FitnessLevel.Moderate, 0.95 },       // Plus efficace
        { FitnessLevel.Active, 0.90 },
        { FitnessLevel.VeryActive, 0.85 }      // Très efficace = moins de calories
    };

    public CalorieCalculator(ILogger<CalorieCalculator> logger)
    {
        _logger = logger;
    }

    public void EnrichItinerary(Itinerary itinerary, UserProfile? userProfile = null)
    {
        double totalCalories = 0;

        foreach (var leg in itinerary.Legs)
        {
            var calories = CalculateLegCalories(leg, userProfile);
            leg.Metrics.CaloriesBurned = calories;
            totalCalories += calories;
        }

        itinerary.Metrics.TotalCaloriesBurned = totalCalories;

        _logger.LogDebug(
            "Calculated calories burned: {Calories:F1} kcal for itinerary {Id} " +
            "(Weight: {Weight}kg, Active duration: {Duration}min)",
            totalCalories, itinerary.Id,
            userProfile?.WeightKg ?? DefaultWeightKg,
            itinerary.Legs.Where(l => l.Mode.IsActive()).Sum(l => l.DurationSeconds) / 60.0);
    }

    private static double CalculateLegCalories(Leg leg, UserProfile? userProfile = null)
    {
        // Seuls les modes actifs brûlent des calories significatives
        if (!leg.Mode.IsActive())
        {
            return 0.0;
        }

        var durationHours = leg.DurationSeconds / 3600.0;
        var weightKg = userProfile?.WeightKg ?? DefaultWeightKg;

        // Calculer les calories de base avec MET
        var met = CalculateAdjustedMET(leg, userProfile);
        var baseCalories = met * weightKg * durationHours * 1.05;

        // Appliquer les ajustements physiologiques
        var ageAdjustment = userProfile?.Age != null
            ? AgeAdjustments[GetAgeGroup(userProfile.Age.Value)]
            : 1.0;

        var sexAdjustment = userProfile?.IsMale == true ? MaleFactor : FemaleFactor;

        var fitnessAdjustment = userProfile?.FitnessLevel != null
            ? FitnessAdjustments[userProfile.FitnessLevel.Value]
            : 1.0;

        var adjustedCalories = baseCalories * ageAdjustment * sexAdjustment * fitnessAdjustment;

        return adjustedCalories;
    }

    /// <summary>
    /// Calcule le MET ajusté selon la vitesse et les conditions du trajet
    /// </summary>
    private static double CalculateAdjustedMET(Leg leg, UserProfile? userProfile)
    {
        var baseMET = leg.Mode.GetMET();

        // Ajuster le MET selon la vitesse réelle
        if (leg.DistanceMeters > 0 && leg.DurationSeconds > 0)
        {
            var speedKmh = (leg.DistanceMeters / 1000.0) / (leg.DurationSeconds / 3600.0);

            baseMET = leg.Mode switch
            {
                TransportMode.Walk => speedKmh switch
                {
                    < 3.0 => 2.5,   // Marche très lente
                    < 4.5 => 3.0,   // Marche lente
                    < 5.5 => 3.5,   // Marche normale
                    < 6.5 => 5.0,   // Marche rapide
                    _ => 6.5        // Marche très rapide
                },
                TransportMode.Bike or TransportMode.BikeShare => speedKmh switch
                {
                    < 10.0 => 3.5,   // Vélo très lent (promenade)
                    < 16.0 => 4.0,   // Vélo loisir
                    < 19.0 => 6.8,   // Vélo transport
                    < 22.0 => 8.0,   // Vélo rapide
                    _ => 10.0        // Vélo très rapide
                },
                TransportMode.EBike => speedKmh switch
                {
                    < 15.0 => 2.5,
                    < 25.0 => 3.5,
                    _ => 4.5
                },
                _ => baseMET
            };
        }

        // Ajustement pour pente (si données disponibles - future feature)
        // var elevationGainMeters = leg.Metadata.GetValueOrDefault("elevation_gain", "0");
        // Si montée importante, augmenter le MET

        return baseMET;
    }

    private static AgeGroup GetAgeGroup(int age)
    {
        return age switch
        {
            < 13 => AgeGroup.Child,
            < 20 => AgeGroup.Teen,
            < 50 => AgeGroup.Adult,
            < 65 => AgeGroup.MiddleAge,
            _ => AgeGroup.Senior
        };
    }

    /// <summary>
    /// Calcule les bénéfices santé d'un trajet actif
    /// </summary>
    public static HealthBenefits CalculateHealthBenefits(Itinerary itinerary)
    {
        var activeLegs = itinerary.Legs.Where(l => l.Mode.IsActive()).ToList();
        var activeDurationMinutes = activeLegs.Sum(l => l.DurationSeconds) / 60.0;
        var activeDistanceKm = activeLegs.Sum(l => l.DistanceMeters) / 1000.0;

        // OMS recommande 150 min/semaine d'activité modérée (soit ~21 min/jour)
        var dailyActivityGoalPercent = Math.Min(100, (activeDurationMinutes / 21.0) * 100.0);

        return new HealthBenefits
        {
            CaloriesBurned = itinerary.Metrics.TotalCaloriesBurned,
            ActiveDurationMinutes = activeDurationMinutes,
            ActiveDistanceKm = activeDistanceKm,
            DailyActivityGoalPercent = dailyActivityGoalPercent,
            StepsEquivalent = (int)(activeDistanceKm * 1300) // ~1300 pas par km
        };
    }
}

/// <summary>
/// Profil utilisateur pour calcul personnalisé des calories
/// </summary>
public class UserProfile
{
    public double? WeightKg { get; set; }
    public int? Age { get; set; }
    public bool? IsMale { get; set; }
    public FitnessLevel? FitnessLevel { get; set; }
}

public enum AgeGroup
{
    Child,      // < 13 ans
    Teen,       // 13-19 ans
    Adult,      // 20-49 ans
    MiddleAge,  // 50-64 ans
    Senior      // 65+ ans
}

public enum FitnessLevel
{
    Sedentary,    // Peu ou pas d'exercice
    Light,        // Exercice léger 1-3 jours/semaine
    Moderate,     // Exercice modéré 3-5 jours/semaine
    Active,       // Exercice intense 6-7 jours/semaine
    VeryActive    // Exercice très intense quotidien + travail physique
}

/// <summary>
/// Bénéfices santé d'un trajet
/// </summary>
public class HealthBenefits
{
    public double CaloriesBurned { get; set; }
    public double ActiveDurationMinutes { get; set; }
    public double ActiveDistanceKm { get; set; }
    public double DailyActivityGoalPercent { get; set; }
    public int StepsEquivalent { get; set; }
}
