namespace RoutingService.Domain.ValueObjects;

/// <summary>
/// Représente une demande de trajet
/// </summary>
public record Journey
{
    public required Location Origin { get; init; }
    public required Location Destination { get; init; }
    public DateTime DepartureTime { get; init; }
    public DateTime? ArrivalTime { get; init; }
    public List<TransportMode> AllowedModes { get; init; } = new();
    public OptimizationProfile Profile { get; init; } = OptimizationProfile.Fastest;
    public JourneyPreferences Preferences { get; init; } = new();
}

/// <summary>
/// Représente une localisation géographique
/// </summary>
public record Location
{
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public string? Address { get; init; }
    public string? Name { get; init; }
}

/// <summary>
/// Profils d'optimisation prédéfinis
/// </summary>
public enum OptimizationProfile
{
    Fastest = 1,
    Cheapest = 2,
    Greenest = 3,
    Healthiest = 4,
    Balanced = 5,
    Custom = 6
}

/// <summary>
/// Préférences utilisateur pour le calcul d'itinéraire
/// </summary>
public record JourneyPreferences
{
    /// <summary>
    /// Poids personnalisés pour l'optimisation multi-critères (somme doit = 1.0)
    /// </summary>
    public OptimizationWeights? CustomWeights { get; init; }

    /// <summary>
    /// Nombre maximum de correspondances acceptées
    /// </summary>
    public int? MaxTransfers { get; init; }

    /// <summary>
    /// Distance maximum de marche en mètres
    /// </summary>
    public double? MaxWalkDistance { get; init; }

    /// <summary>
    /// Vitesse de marche en km/h (défaut: 5 km/h)
    /// </summary>
    public double WalkSpeed { get; init; } = 5.0;

    /// <summary>
    /// Vitesse de vélo en km/h (défaut: 15 km/h)
    /// </summary>
    public double BikeSpeed { get; init; } = 15.0;

    /// <summary>
    /// Préfère les itinéraires accessibles PMR
    /// </summary>
    public bool AccessibleOnly { get; init; } = false;

    /// <summary>
    /// Éviter les escaliers
    /// </summary>
    public bool AvoidStairs { get; init; } = false;
}

/// <summary>
/// Poids pour l'optimisation multi-critères
/// Score = α*temps + β*coût + γ*carbone + δ*confort + ε*calories
/// </summary>
public record OptimizationWeights
{
    public double Time { get; init; } = 0.4;
    public double Cost { get; init; } = 0.2;
    public double Carbon { get; init; } = 0.2;
    public double Comfort { get; init; } = 0.15;
    public double Calories { get; init; } = 0.05;

    public void Validate()
    {
        var sum = Time + Cost + Carbon + Comfort + Calories;
        if (Math.Abs(sum - 1.0) > 0.001)
        {
            throw new ArgumentException($"Weights sum must equal 1.0, got {sum}");
        }
    }

    /// <summary>
    /// Retourne les poids par défaut selon le profil
    /// </summary>
    public static OptimizationWeights FromProfile(OptimizationProfile profile)
    {
        return profile switch
        {
            OptimizationProfile.Fastest => new OptimizationWeights
            {
                Time = 0.7, Cost = 0.1, Carbon = 0.1, Comfort = 0.05, Calories = 0.05
            },
            OptimizationProfile.Cheapest => new OptimizationWeights
            {
                Time = 0.2, Cost = 0.6, Carbon = 0.1, Comfort = 0.05, Calories = 0.05
            },
            OptimizationProfile.Greenest => new OptimizationWeights
            {
                Time = 0.15, Cost = 0.15, Carbon = 0.5, Comfort = 0.1, Calories = 0.1
            },
            OptimizationProfile.Healthiest => new OptimizationWeights
            {
                Time = 0.15, Cost = 0.15, Carbon = 0.15, Comfort = 0.1, Calories = 0.45
            },
            OptimizationProfile.Balanced => new OptimizationWeights
            {
                Time = 0.25, Cost = 0.25, Carbon = 0.25, Comfort = 0.15, Calories = 0.1
            },
            _ => new OptimizationWeights()
        };
    }
}
