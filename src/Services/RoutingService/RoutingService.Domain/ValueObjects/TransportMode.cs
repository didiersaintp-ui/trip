namespace RoutingService.Domain.ValueObjects;

/// <summary>
/// Modes de transport disponibles pour le calcul d'itinéraires
/// </summary>
public enum TransportMode
{
    Walk = 1,
    Bike = 2,
    EBike = 3,
    Scooter = 4,
    EScooter = 5,
    Bus = 10,
    BusElectric = 11,
    BusHybrid = 12,
    Tram = 20,
    Metro = 21,
    RegionalRail = 22,
    Train = 30,
    Intercity = 31,
    HighSpeedTrain = 32,
    Ferry = 40,
    Car = 50,
    CarElectric = 51,
    Carpool2 = 52,
    Carpool3 = 53,
    Carpool4 = 54,
    Taxi = 60,
    RideShare = 61,
    BikeShare = 70,
    ScooterShare = 71,
    Motorcycle = 80,
    Plane = 90
}

/// <summary>
/// Extensions pour TransportMode
/// </summary>
public static class TransportModeExtensions
{
    public static bool IsActive(this TransportMode mode)
    {
        return mode is TransportMode.Walk or TransportMode.Bike or TransportMode.EBike
            or TransportMode.Scooter;
    }

    public static bool IsPublicTransport(this TransportMode mode)
    {
        return mode is TransportMode.Bus or TransportMode.BusElectric or TransportMode.BusHybrid
            or TransportMode.Tram or TransportMode.Metro or TransportMode.RegionalRail
            or TransportMode.Train or TransportMode.Intercity or TransportMode.HighSpeedTrain
            or TransportMode.Ferry;
    }

    public static bool IsShared(this TransportMode mode)
    {
        return mode is TransportMode.BikeShare or TransportMode.ScooterShare
            or TransportMode.Carpool2 or TransportMode.Carpool3 or TransportMode.Carpool4
            or TransportMode.RideShare;
    }

    /// <summary>
    /// Émission de CO2 en g/km/passager
    /// Source: ADEME Base Carbone 2024
    /// Données incluant l'amortissement du matériel et le mix électrique français (60g CO2/kWh)
    /// </summary>
    public static double GetCarbonEmissionPerKm(this TransportMode mode)
    {
        return mode switch
        {
            // Modes actifs (zéro émission directe)
            TransportMode.Walk => 0,
            TransportMode.Bike => 0,
            TransportMode.EBike => 2.5,              // Production électricité + amortissement batterie
            TransportMode.Scooter => 0,              // Manuel
            TransportMode.EScooter => 20,            // Trottinette électrique partagée (avec repositionnement)
            TransportMode.BikeShare => 0,            // Vélo mécanique partagé
            TransportMode.ScooterShare => 20,        // Trottinette électrique partagée

            // Transport en commun thermique
            TransportMode.Bus => 68,                 // Bus thermique moyen
            TransportMode.BusHybrid => 45,           // Bus hybride
            TransportMode.BusElectric => 20,         // Bus électrique (mix FR)

            // Transport en commun électrique (rail)
            TransportMode.Tram => 4,                 // Tramway
            TransportMode.Metro => 4,                // Métro
            TransportMode.RegionalRail => 6,         // RER / S-Bahn

            // Trains
            TransportMode.Train => 29.4,             // TER (train régional)
            TransportMode.Intercity => 26,           // Intercités
            TransportMode.HighSpeedTrain => 3.2,     // TGV / ICE

            // Autres
            TransportMode.Ferry => 115,              // Ferry maritime

            // Voitures
            TransportMode.Car => 218,                // Voiture thermique seul
            TransportMode.CarElectric => 20,         // Voiture électrique (mix FR)
            TransportMode.Carpool2 => 109,           // Covoiturage 2 personnes (218/2)
            TransportMode.Carpool3 => 73,            // Covoiturage 3 personnes (218/3)
            TransportMode.Carpool4 => 54.5,          // Covoiturage 4 personnes (218/4)
            TransportMode.Taxi => 218,               // Taxi (1 passager)
            TransportMode.RideShare => 109,          // VTC partagé (moyenne 2 passagers)

            // Deux-roues motorisés
            TransportMode.Motorcycle => 187,         // Moto

            // Aérien
            TransportMode.Plane => 258,              // Avion court-courrier (<1000km)

            _ => 0
        };
    }

    /// <summary>
    /// Retourne le MET (Metabolic Equivalent of Task) pour chaque mode de transport actif
    /// Source: Compendium of Physical Activities (Ainsworth et al.)
    /// MET = rapport entre le métabolisme pendant l'activité et le métabolisme au repos
    /// </summary>
    public static double GetMET(this TransportMode mode)
    {
        return mode switch
        {
            // Marche
            TransportMode.Walk => 3.5,               // Marche normale 5 km/h (peut varier 2.5-5.0 selon vitesse)

            // Vélo
            TransportMode.Bike => 6.8,               // Vélo transport 16-19 km/h (peut varier 4.0-10.0 selon vitesse)
            TransportMode.BikeShare => 6.8,          // Vélo en libre-service
            TransportMode.EBike => 3.5,              // Vélo électrique (assistance)

            // Trottinettes
            TransportMode.Scooter => 4.5,            // Trottinette manuelle
            TransportMode.EScooter => 1.5,           // Trottinette électrique (effort minimal)
            TransportMode.ScooterShare => 1.5,       // Trottinette électrique partagée

            _ => 1.0 // Métabolisme au repos pour les modes non actifs
        };
    }

    /// <summary>
    /// Calcule les calories brûlées par heure pour un poids donné
    /// Formule: Calories/heure = MET × Poids(kg) × 1.05 (correction métabolique)
    /// Poids par défaut: 70kg (adulte moyen)
    /// </summary>
    public static double GetCaloriesPerHour(this TransportMode mode, double weightKg = 70.0)
    {
        var met = mode.GetMET();
        // Formule scientifique: kcal/h = MET × poids(kg) × 1.05
        return met * weightKg * 1.05;
    }

    /// <summary>
    /// Retourne la vitesse moyenne typique pour chaque mode (km/h)
    /// </summary>
    public static double GetTypicalSpeed(this TransportMode mode)
    {
        return mode switch
        {
            TransportMode.Walk => 5.0,
            TransportMode.Bike => 17.0,
            TransportMode.BikeShare => 15.0,
            TransportMode.EBike => 22.0,
            TransportMode.Scooter => 10.0,
            TransportMode.EScooter => 20.0,
            TransportMode.ScooterShare => 18.0,
            TransportMode.Bus => 18.0,
            TransportMode.BusElectric => 18.0,
            TransportMode.BusHybrid => 18.0,
            TransportMode.Tram => 22.0,
            TransportMode.Metro => 30.0,
            TransportMode.RegionalRail => 40.0,
            TransportMode.Train => 90.0,
            TransportMode.Intercity => 120.0,
            TransportMode.HighSpeedTrain => 250.0,
            TransportMode.Car => 50.0,
            TransportMode.CarElectric => 50.0,
            TransportMode.Taxi => 40.0,
            TransportMode.Motorcycle => 60.0,
            TransportMode.Ferry => 30.0,
            TransportMode.Plane => 700.0,
            _ => 20.0
        };
    }
}
