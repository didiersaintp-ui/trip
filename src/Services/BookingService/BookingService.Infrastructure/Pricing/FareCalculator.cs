using Microsoft.Extensions.Logging;

namespace BookingService.Infrastructure.Pricing;

/// <summary>
/// Calculateur de tarifs complexe pour les transports
/// Prend en compte: zones, réductions, abonnements, tarifs dynamiques, intermodalité
/// </summary>
public class FareCalculator
{
    private readonly ILogger<FareCalculator> _logger;

    // TVA applicable en France
    private const decimal VATRate = 0.10m; // 10% pour transport

    // Tarifs de base par km (en euros) - à ajuster selon région
    private static readonly Dictionary<TransportType, decimal> BaseRatesPerKm = new()
    {
        { TransportType.Metro, 0.0m },           // Forfait
        { TransportType.Bus, 0.0m },             // Forfait
        { TransportType.Tram, 0.0m },            // Forfait
        { TransportType.RegionalTrain, 0.12m },  // TER
        { TransportType.Intercity, 0.15m },      // Intercités
        { TransportType.HighSpeedTrain, 0.22m }, // TGV (base, hors Yield Management)
        { TransportType.Ferry, 0.18m }
    };

    // Tarifs forfaitaires urbains (Île-de-France comme référence)
    private static readonly Dictionary<int, decimal> ParisZoneFares = new()
    {
        { 1, 1.90m },  // Ticket t+ (zone 1)
        { 2, 3.65m },  // Zones 1-2
        { 3, 5.25m },  // Zones 1-3
        { 4, 7.50m },  // Zones 1-4
        { 5, 11.45m }  // Zones 1-5
    };

    public FareCalculator(ILogger<FareCalculator> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Calcule le tarif pour un trajet
    /// </summary>
    public FareCalculation CalculateFare(
        Journey journey,
        PassengerProfile passenger,
        DateTime travelDate)
    {
        var calculation = new FareCalculation
        {
            PassengerType = passenger.Type,
            TravelDate = travelDate
        };

        // 1. CALCULER LE TARIF PLEIN
        foreach (var leg in journey.Legs)
        {
            var legFare = CalculateLegFare(leg, travelDate);
            calculation.LegFares.Add(legFare);
            calculation.FullFare += legFare.Amount;
        }

        // 2. APPLIQUER INTÉGRATION TARIFAIRE (correspondances)
        ApplyIntermodalIntegration(calculation, journey);

        // 3. APPLIQUER RÉDUCTIONS
        ApplyDiscounts(calculation, passenger);

        // 4. VÉRIFIER ABONNEMENTS EXISTANTS
        ApplySubscriptions(calculation, passenger);

        // 5. VÉRIFIER CARNETS/PACKAGES
        ApplyTicketPackages(calculation, passenger);

        // 6. CALCULER TVA
        calculation.VAT = calculation.FinalFare * VATRate;

        // 7. PRIX FINAL TTC
        calculation.FinalFareWithVAT = calculation.FinalFare + calculation.VAT;

        _logger.LogInformation(
            "Fare calculation: Full={FullFare:C}, Discount={Discount:C}, " +
            "Final={FinalFare:C} (incl. VAT {VAT:C}) for {PassengerType}",
            calculation.FullFare, calculation.TotalDiscount,
            calculation.FinalFareWithVAT, calculation.VAT, passenger.Type);

        return calculation;
    }

    /// <summary>
    /// Calcule le tarif pour un segment
    /// </summary>
    private LegFare CalculateLegFare(JourneyLeg leg, DateTime travelDate)
    {
        var legFare = new LegFare
        {
            LegId = leg.Id,
            TransportType = leg.TransportType
        };

        // TRANSPORT URBAIN (forfait par zone)
        if (IsUrbanTransport(leg.TransportType))
        {
            var zones = CalculateZones(leg);
            legFare.Amount = GetZoneFare(zones, leg.Region);
            legFare.FareType = FareType.ZoneBased;
            legFare.Zones = zones;
        }
        // TRANSPORT LONGUE DISTANCE (tarif au km + yield management)
        else if (IsLongDistanceTransport(leg.TransportType))
        {
            var distanceKm = leg.DistanceMeters / 1000.0;
            var baseRate = BaseRatesPerKm.GetValueOrDefault(leg.TransportType, 0.15m);
            legFare.Amount = (decimal)distanceKm * baseRate;
            legFare.FareType = FareType.DistanceBased;

            // Appliquer Yield Management (tarifs dynamiques) pour TGV/Intercités
            if (leg.TransportType == TransportType.HighSpeedTrain ||
                leg.TransportType == TransportType.Intercity)
            {
                var yieldFactor = CalculateYieldManagementFactor(travelDate, leg);
                legFare.Amount *= yieldFactor;
                legFare.YieldManagementApplied = true;
                legFare.YieldFactor = yieldFactor;
            }
        }
        // AUTRES MODES
        else
        {
            legFare.Amount = 0.0m; // Marche, vélo = gratuit
            legFare.FareType = FareType.Free;
        }

        return legFare;
    }

    /// <summary>
    /// Applique l'intégration tarifaire intermodale
    /// Évite de payer plusieurs fois pour des correspondances
    /// </summary>
    private void ApplyIntermodalIntegration(FareCalculation calculation, Journey journey)
    {
        // Règle: en zone urbaine, un seul ticket couvre toutes les correspondances pendant 1h30
        var urbanLegs = calculation.LegFares
            .Where(f => IsUrbanTransport(f.TransportType))
            .ToList();

        if (urbanLegs.Count > 1)
        {
            // Prendre le tarif le plus élevé, annuler les autres
            var maxUrbanFare = urbanLegs.Max(f => f.Amount);
            var urbanTotal = urbanLegs.Sum(f => f.Amount);
            var intermodalDiscount = urbanTotal - maxUrbanFare;

            if (intermodalDiscount > 0)
            {
                calculation.Discounts.Add(new Discount
                {
                    Type = DiscountType.IntermodalIntegration,
                    Description = "Intégration tarifaire correspondances",
                    Amount = intermodalDiscount
                });
            }
        }
    }

    /// <summary>
    /// Applique les réductions tarifaires selon le profil passager
    /// </summary>
    private void ApplyDiscounts(FareCalculation calculation, PassengerProfile passenger)
    {
        var discountRate = passenger.Type switch
        {
            PassengerType.Child => 0.50m,           // -50% enfant (4-11 ans)
            PassengerType.Youth => 0.30m,           // -30% jeune (12-25 ans)
            PassengerType.Student => 0.30m,         // -30% étudiant
            PassengerType.Senior => 0.25m,          // -25% senior (60+ ans)
            PassengerType.Unemployed => 0.50m,      // -50% demandeur d'emploi
            PassengerType.Disabled => 0.50m,        // -50% PMR
            PassengerType.Military => 0.30m,        // -30% militaire
            PassengerType.LargeFamily => 0.40m,     // -40% famille nombreuse
            _ => 0.0m
        };

        if (discountRate > 0)
        {
            var discountAmount = calculation.FullFare * discountRate;
            calculation.Discounts.Add(new Discount
            {
                Type = DiscountType.PassengerCategory,
                Description = $"Réduction {passenger.Type}",
                Rate = discountRate,
                Amount = discountAmount
            });
        }

        // Carte de réduction spécifique (ex: Carte Avantage SNCF)
        if (passenger.HasDiscountCard)
        {
            var cardDiscount = calculation.FullFare * 0.30m; // -30% avec carte
            calculation.Discounts.Add(new Discount
            {
                Type = DiscountType.DiscountCard,
                Description = "Carte de réduction",
                Rate = 0.30m,
                Amount = cardDiscount
            });
        }
    }

    /// <summary>
    /// Applique les abonnements existants
    /// </summary>
    private void ApplySubscriptions(FareCalculation calculation, PassengerProfile passenger)
    {
        if (passenger.Subscriptions == null || !passenger.Subscriptions.Any())
            return;

        foreach (var subscription in passenger.Subscriptions)
        {
            if (!subscription.IsValid)
                continue;

            // Navigo (Île-de-France)
            if (subscription.Type == SubscriptionType.MonthlyPass)
            {
                // Si abonnement Navigo, trajets urbains IDF gratuits
                var urbanLegsInZones = calculation.LegFares
                    .Where(f => IsUrbanTransport(f.TransportType) &&
                               f.Zones <= subscription.MaxZones)
                    .ToList();

                foreach (var leg in urbanLegsInZones)
                {
                    calculation.Subscriptions.Add(new SubscriptionUsage
                    {
                        SubscriptionType = subscription.Type,
                        Description = $"Inclus dans {subscription.Name}",
                        Amount = leg.Amount
                    });
                }
            }
            // Abonnement TER illimité régional
            else if (subscription.Type == SubscriptionType.RegionalPass)
            {
                var terLegs = calculation.LegFares
                    .Where(f => f.TransportType == TransportType.RegionalTrain &&
                               f.Amount > 0)
                    .ToList();

                foreach (var leg in terLegs)
                {
                    calculation.Subscriptions.Add(new SubscriptionUsage
                    {
                        SubscriptionType = subscription.Type,
                        Description = $"Inclus dans {subscription.Name}",
                        Amount = leg.Amount
                    });
                }
            }
        }
    }

    /// <summary>
    /// Applique les carnets/packages de tickets
    /// </summary>
    private void ApplyTicketPackages(FareCalculation calculation, PassengerProfile passenger)
    {
        // Carnet 10 tickets = prix de 8 tickets (-20%)
        if (passenger.HasTicketBooklet)
        {
            var urbanFares = calculation.LegFares
                .Where(f => IsUrbanTransport(f.TransportType))
                .Sum(f => f.Amount);

            if (urbanFares > 0)
            {
                var bookletDiscount = urbanFares * 0.20m;
                calculation.Discounts.Add(new Discount
                {
                    Type = DiscountType.TicketBooklet,
                    Description = "Carnet 10 tickets",
                    Rate = 0.20m,
                    Amount = bookletDiscount
                });
            }
        }
    }

    /// <summary>
    /// Calcule le facteur de Yield Management (tarifs dynamiques)
    /// Facteurs: date de réservation, jour de la semaine, heure, remplissage
    /// </summary>
    private decimal CalculateYieldManagementFactor(DateTime travelDate, JourneyLeg leg)
    {
        var factor = 1.0m; // Base

        // 1. ANTICIPATION DE RÉSERVATION
        var daysInAdvance = (travelDate - DateTime.UtcNow).TotalDays;
        factor *= daysInAdvance switch
        {
            > 60 => 0.70m,   // Résa très anticipée: -30%
            > 30 => 0.80m,   // Résa anticipée: -20%
            > 14 => 0.90m,   // Résa 2 semaines: -10%
            > 7 => 1.0m,     // Résa 1 semaine: tarif normal
            > 3 => 1.2m,     // Résa dernière minute: +20%
            _ => 1.5m        // Jour même: +50%
        };

        // 2. JOUR DE LA SEMAINE
        var dayOfWeek = travelDate.DayOfWeek;
        factor *= dayOfWeek switch
        {
            DayOfWeek.Friday => 1.15m,   // Vendredi chargé: +15%
            DayOfWeek.Sunday => 1.10m,   // Dimanche retours: +10%
            _ => 1.0m
        };

        // 3. HEURE DE DÉPART (heures de pointe)
        var hour = travelDate.Hour;
        if ((hour >= 7 && hour <= 9) || (hour >= 17 && hour <= 19))
        {
            factor *= 1.10m; // Heures de pointe: +10%
        }

        // 4. PÉRIODE (vacances, fêtes)
        if (IsHolidayPeriod(travelDate))
        {
            factor *= 1.25m; // Vacances: +25%
        }

        // 5. REMPLISSAGE PRÉVU (simulé - à intégrer avec données réelles)
        // var occupancy = GetPredictedOccupancy(leg, travelDate);
        // if (occupancy > 0.8) factor *= 1.20m;  // Presque complet: +20%
        // else if (occupancy < 0.4) factor *= 0.85m;  // Peu rempli: -15%

        return Math.Max(0.60m, Math.Min(2.0m, factor)); // Clamp entre -40% et +100%
    }

    /// <summary>
    /// Calcule le nombre de zones traversées
    /// </summary>
    private int CalculateZones(JourneyLeg leg)
    {
        // Simplification: calculer selon distance
        // Dans la réalité, utiliser données GTFS des zones
        var distanceKm = leg.DistanceMeters / 1000.0;
        return distanceKm switch
        {
            < 5 => 1,
            < 10 => 2,
            < 15 => 3,
            < 25 => 4,
            _ => 5
        };
    }

    /// <summary>
    /// Retourne le tarif pour un nombre de zones donné
    /// </summary>
    private decimal GetZoneFare(int zones, string? region)
    {
        // Par défaut, tarifs Île-de-France
        // À étendre avec tarifs d'autres régions
        return ParisZoneFares.GetValueOrDefault(zones, 11.45m);
    }

    private bool IsUrbanTransport(TransportType type)
    {
        return type is TransportType.Metro or TransportType.Bus or
               TransportType.Tram or TransportType.RegionalRail;
    }

    private bool IsLongDistanceTransport(TransportType type)
    {
        return type is TransportType.Intercity or TransportType.HighSpeedTrain;
    }

    private bool IsHolidayPeriod(DateTime date)
    {
        var month = date.Month;
        // Vacances d'été, Noël, février, Pâques
        return month is 7 or 8 or 12 ||
               (month == 2 && date.Day >= 10) ||
               (month == 4 && date.Day >= 10);
    }
}

// ==================== TYPES ====================

public enum TransportType
{
    Walk,
    Bike,
    Bus,
    Tram,
    Metro,
    RegionalRail,
    RegionalTrain,
    Intercity,
    HighSpeedTrain,
    Ferry
}

public enum PassengerType
{
    Adult,
    Child,           // 4-11 ans
    Youth,           // 12-25 ans
    Student,
    Senior,          // 60+ ans
    Unemployed,
    Disabled,
    Military,
    LargeFamily      // Famille nombreuse (3+ enfants)
}

public enum SubscriptionType
{
    None,
    MonthlyPass,     // Navigo, etc.
    WeeklyPass,
    RegionalPass,    // TER illimité
    AnnualPass
}

public enum DiscountType
{
    PassengerCategory,
    DiscountCard,
    IntermodalIntegration,
    TicketBooklet,
    EarlyBooking,
    GroupDiscount
}

public enum FareType
{
    Free,
    ZoneBased,
    DistanceBased,
    Flat
}

// ==================== MODÈLES ====================

public class Journey
{
    public List<JourneyLeg> Legs { get; set; } = new();
}

public class JourneyLeg
{
    public Guid Id { get; set; }
    public TransportType TransportType { get; set; }
    public double DistanceMeters { get; set; }
    public string? Region { get; set; }
}

public class PassengerProfile
{
    public PassengerType Type { get; set; } = PassengerType.Adult;
    public bool HasDiscountCard { get; set; }
    public bool HasTicketBooklet { get; set; }
    public List<Subscription>? Subscriptions { get; set; }
}

public class Subscription
{
    public SubscriptionType Type { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsValid { get; set; }
    public int MaxZones { get; set; } = 5;
    public DateTime ExpiryDate { get; set; }
}

// ==================== RÉSULTATS ====================

public class FareCalculation
{
    public PassengerType PassengerType { get; set; }
    public DateTime TravelDate { get; set; }

    // Tarifs par segment
    public List<LegFare> LegFares { get; set; } = new();

    // Tarif plein
    public decimal FullFare { get; set; }

    // Réductions appliquées
    public List<Discount> Discounts { get; set; } = new();

    // Abonnements utilisés
    public List<SubscriptionUsage> Subscriptions { get; set; } = new();

    // Montant total des réductions
    public decimal TotalDiscount => Discounts.Sum(d => d.Amount) +
                                     Subscriptions.Sum(s => s.Amount);

    // Tarif final HT
    public decimal FinalFare => Math.Max(0, FullFare - TotalDiscount);

    // TVA
    public decimal VAT { get; set; }

    // Tarif final TTC
    public decimal FinalFareWithVAT { get; set; }
}

public class LegFare
{
    public Guid LegId { get; set; }
    public TransportType TransportType { get; set; }
    public FareType FareType { get; set; }
    public decimal Amount { get; set; }
    public int Zones { get; set; }
    public bool YieldManagementApplied { get; set; }
    public decimal YieldFactor { get; set; } = 1.0m;
}

public class Discount
{
    public DiscountType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
}

public class SubscriptionUsage
{
    public SubscriptionType SubscriptionType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
