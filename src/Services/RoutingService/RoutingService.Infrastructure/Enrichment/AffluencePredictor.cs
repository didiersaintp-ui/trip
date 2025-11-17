using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Prédit le niveau d'affluence des transports en commun
/// Basé sur : historique, événements, météo, temps réel, machine learning
/// </summary>
public class AffluencePredictor
{
    private readonly ILogger<AffluencePredictor> _logger;

    // Facteurs de base par type de transport
    private static readonly Dictionary<TransportMode, double> BaseOccupancyRates = new()
    {
        { TransportMode.Metro, 65.0 },           // Métro généralement bien rempli
        { TransportMode.Bus, 50.0 },             // Bus variable
        { TransportMode.BusElectric, 50.0 },
        { TransportMode.BusHybrid, 50.0 },
        { TransportMode.Tram, 60.0 },            // Tramway populaire
        { TransportMode.RegionalRail, 55.0 },    // RER variable
        { TransportMode.Train, 45.0 },           // TER peu rempli
        { TransportMode.Intercity, 60.0 },       // Intercités correct
        { TransportMode.HighSpeedTrain, 75.0 }   // TGV bien rempli
    };

    // Facteurs multiplicatifs par heure de la journée
    private static readonly Dictionary<int, double> HourlyFactors = new()
    {
        { 0, 0.1 }, { 1, 0.05 }, { 2, 0.05 }, { 3, 0.05 }, { 4, 0.1 }, { 5, 0.3 },
        { 6, 0.7 }, { 7, 1.4 },  { 8, 1.8 },  { 9, 1.3 },  { 10, 0.9 }, { 11, 0.8 },
        { 12, 1.0 }, { 13, 0.9 }, { 14, 0.8 }, { 15, 0.9 }, { 16, 1.2 }, { 17, 1.6 },
        { 18, 1.9 }, { 19, 1.5 }, { 20, 1.0 }, { 21, 0.7 }, { 22, 0.4 }, { 23, 0.2 }
    };

    // Facteurs par jour de la semaine
    private static readonly Dictionary<DayOfWeek, double> DayOfWeekFactors = new()
    {
        { DayOfWeek.Monday, 1.0 },
        { DayOfWeek.Tuesday, 1.0 },
        { DayOfWeek.Wednesday, 1.0 },
        { DayOfWeek.Thursday, 1.0 },
        { DayOfWeek.Friday, 1.1 },       // Vendredi légèrement plus chargé
        { DayOfWeek.Saturday, 0.6 },     // Week-end moins chargé
        { DayOfWeek.Sunday, 0.4 }        // Dimanche très calme
    };

    public AffluencePredictor(ILogger<AffluencePredictor> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Enrichit un itinéraire avec des prédictions d'affluence
    /// </summary>
    public void EnrichItinerary(Itinerary itinerary)
    {
        foreach (var leg in itinerary.Legs)
        {
            // Seuls les transports en commun ont une affluence significative
            if (!leg.Mode.IsPublicTransport() || leg.Transit == null)
            {
                continue;
            }

            // Si données temps réel disponibles, les utiliser directement
            if (leg.Transit.CrowdingLevel.HasValue)
            {
                _logger.LogDebug(
                    "Using real-time crowding data: {Level}% for leg {LegId}",
                    leg.Transit.CrowdingLevel.Value, leg.Id);
                continue;
            }

            // Sinon, prédire l'affluence
            var prediction = PredictCrowdingLevel(leg);
            leg.Transit.CrowdingLevel = (int)prediction.Level;

            _logger.LogDebug(
                "Predicted crowding: {Level}% ({Category}) for {Mode} at {Time} " +
                "(Confidence: {Confidence:P0})",
                prediction.Level, prediction.Category, leg.Mode,
                leg.StartTime.ToString("HH:mm"), prediction.Confidence);
        }
    }

    /// <summary>
    /// Prédit le niveau d'affluence pour un segment
    /// </summary>
    private CrowdingPrediction PredictCrowdingLevel(Leg leg)
    {
        // 1. TAUX DE BASE par mode de transport
        var baseRate = BaseOccupancyRates.GetValueOrDefault(leg.Mode, 50.0);

        // 2. FACTEUR HORAIRE (heures de pointe)
        var hour = leg.StartTime.Hour;
        var hourlyFactor = HourlyFactors.GetValueOrDefault(hour, 1.0);

        // 3. FACTEUR JOUR DE LA SEMAINE
        var dayOfWeek = leg.StartTime.DayOfWeek;
        var dayFactor = DayOfWeekFactors.GetValueOrDefault(dayOfWeek, 1.0);

        // 4. FACTEUR VACANCES SCOLAIRES (approximation simple)
        var isSchoolHoliday = IsSchoolHoliday(leg.StartTime);
        var holidayFactor = isSchoolHoliday ? 0.7 : 1.0;  // Moins d'affluence pendant vacances

        // 5. FACTEUR ÉVÉNEMENTS (à implémenter avec API événements)
        var eventFactor = 1.0;
        // TODO: Intégrer API événements (concerts, matchs, manifestations)
        // if (HasMajorEvent(leg.StartLocation, leg.StartTime))
        //     eventFactor = 1.5;

        // 6. FACTEUR MÉTÉO (à implémenter avec API météo)
        var weatherFactor = 1.0;
        // TODO: Intégrer API météo
        // if (IsRaining(leg.StartTime))
        //     weatherFactor = 1.2;  // Plus d'affluence s'il pleut

        // 7. FACTEUR DIRECTION (banlieue → centre le matin, inverse le soir)
        var directionFactor = 1.0;
        if (hour >= 7 && hour <= 9)
        {
            // Matin : flux vers centre-ville
            directionFactor = IsTowardsCityCenter(leg) ? 1.2 : 0.8;
        }
        else if (hour >= 17 && hour <= 19)
        {
            // Soir : flux vers banlieue
            directionFactor = IsTowardsCityCenter(leg) ? 0.8 : 1.2;
        }

        // CALCUL FINAL
        var predictedLevel = baseRate * hourlyFactor * dayFactor * holidayFactor *
                            eventFactor * weatherFactor * directionFactor;

        // Clamp entre 0 et 100, avec possibilité de saturation (>100)
        predictedLevel = Math.Max(0, Math.Min(120, predictedLevel));

        // Calcul de la confiance de la prédiction
        var confidence = CalculateConfidence(leg, isSchoolHoliday);

        return new CrowdingPrediction
        {
            Level = predictedLevel,
            Category = CategorizeLevel(predictedLevel),
            Confidence = confidence,
            Factors = new PredictionFactors
            {
                BaseRate = baseRate,
                HourlyFactor = hourlyFactor,
                DayFactor = dayFactor,
                HolidayFactor = holidayFactor,
                EventFactor = eventFactor,
                WeatherFactor = weatherFactor,
                DirectionFactor = directionFactor
            }
        };
    }

    /// <summary>
    /// Catégorise le niveau d'affluence
    /// </summary>
    private static CrowdingCategory CategorizeLevel(double level)
    {
        return level switch
        {
            < 50 => CrowdingCategory.Low,
            < 75 => CrowdingCategory.Medium,
            < 90 => CrowdingCategory.High,
            < 100 => CrowdingCategory.VeryHigh,
            _ => CrowdingCategory.Saturated
        };
    }

    /// <summary>
    /// Calcule la confiance de la prédiction (0-1)
    /// Plus de données = plus de confiance
    /// </summary>
    private static double CalculateConfidence(Leg leg, bool hasHolidayData)
    {
        var confidence = 0.5; // Base de confiance

        // +0.2 si on a des données historiques (simulé)
        confidence += 0.2;

        // +0.1 si on a des données de vacances
        if (hasHolidayData)
            confidence += 0.1;

        // +0.2 si on a des données d'événements (simulé - à implémenter)
        // confidence += 0.2;

        return Math.Min(1.0, confidence);
    }

    /// <summary>
    /// Détermine si une date est pendant les vacances scolaires
    /// Approximation simple - à remplacer par API calendrier scolaire
    /// </summary>
    private static bool IsSchoolHoliday(DateTime date)
    {
        var month = date.Month;
        var day = date.Day;

        // Vacances d'été (juillet-août)
        if (month == 7 || month == 8)
            return true;

        // Vacances de Noël (20 déc - 5 jan)
        if ((month == 12 && day >= 20) || (month == 1 && day <= 5))
            return true;

        // Vacances de février (approximation)
        if (month == 2 && day >= 10 && day <= 25)
            return true;

        // Vacances de printemps (approximation)
        if (month == 4 && day >= 10 && day <= 25)
            return true;

        // Vacances de Toussaint (approximation)
        if (month == 10 && day >= 20 || (month == 11 && day <= 5))
            return true;

        return false;
    }

    /// <summary>
    /// Détermine si le trajet se dirige vers le centre-ville
    /// Approximation simple basée sur les coordonnées
    /// </summary>
    private static bool IsTowardsCityCenter(Leg leg)
    {
        // Approximation : on considère que le centre-ville est à (0, 0) en coordonnées relatives
        // Dans une vraie implémentation, il faudrait connaître le centre de chaque ville
        var startDistanceToCenter = Math.Sqrt(
            Math.Pow(leg.StartLocation.Latitude, 2) +
            Math.Pow(leg.StartLocation.Longitude, 2));

        var endDistanceToCenter = Math.Sqrt(
            Math.Pow(leg.EndLocation.Latitude, 2) +
            Math.Pow(leg.EndLocation.Longitude, 2));

        return endDistanceToCenter < startDistanceToCenter;
    }

    /// <summary>
    /// Prédiction avec Machine Learning (régression)
    /// À implémenter avec ML.NET ou service externe
    /// </summary>
    public CrowdingPrediction PredictWithML(Leg leg, HistoricalData[] historicalData)
    {
        // TODO: Implémenter avec ML.NET
        // 1. Feature Engineering:
        //    - Hour, DayOfWeek, IsHoliday, Weather, Temperature
        //    - Line, Direction, Station
        //    - Historical average at same time
        //
        // 2. Train regression model:
        //    - Input: features above
        //    - Output: crowding level (0-100)
        //    - Algorithm: Gradient Boosting, Random Forest, or Neural Network
        //
        // 3. Return prediction with confidence interval

        throw new NotImplementedException(
            "ML prediction requires ML.NET integration and trained model");
    }
}

/// <summary>
/// Résultat de prédiction d'affluence
/// </summary>
public class CrowdingPrediction
{
    public double Level { get; set; }                    // 0-120 (peut dépasser 100 si saturé)
    public CrowdingCategory Category { get; set; }
    public double Confidence { get; set; }                // 0-1
    public PredictionFactors Factors { get; set; } = new();
}

/// <summary>
/// Facteurs ayant contribué à la prédiction
/// </summary>
public class PredictionFactors
{
    public double BaseRate { get; set; }
    public double HourlyFactor { get; set; }
    public double DayFactor { get; set; }
    public double HolidayFactor { get; set; }
    public double EventFactor { get; set; }
    public double WeatherFactor { get; set; }
    public double DirectionFactor { get; set; }
}

/// <summary>
/// Catégories d'affluence
/// </summary>
public enum CrowdingCategory
{
    Low,         // < 50%
    Medium,      // 50-75%
    High,        // 75-90%
    VeryHigh,    // 90-100%
    Saturated    // > 100%
}

/// <summary>
/// Données historiques pour ML (structure exemple)
/// </summary>
public class HistoricalData
{
    public DateTime Timestamp { get; set; }
    public string LineId { get; set; } = string.Empty;
    public string StationId { get; set; } = string.Empty;
    public int CrowdingLevel { get; set; }
    public int ValidationsCount { get; set; }
    public bool IsHoliday { get; set; }
    public double Temperature { get; set; }
    public bool IsRaining { get; set; }
    public bool HasEvent { get; set; }
}
