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
    Bus = 5,
    Tram = 6,
    Metro = 7,
    Train = 8,
    RegionalTrain = 9,
    HighSpeedTrain = 10,
    Ferry = 11,
    Car = 12,
    Carpool = 13,
    Taxi = 14,
    RideShare = 15,
    BikeShare = 16,
    ScooterShare = 17
}

/// <summary>
/// Extensions pour TransportMode
/// </summary>
public static class TransportModeExtensions
{
    public static bool IsActive(this TransportMode mode)
    {
        return mode is TransportMode.Walk or TransportMode.Bike or TransportMode.EBike;
    }

    public static bool IsPublicTransport(this TransportMode mode)
    {
        return mode is TransportMode.Bus or TransportMode.Tram or TransportMode.Metro
            or TransportMode.Train or TransportMode.RegionalTrain or TransportMode.HighSpeedTrain
            or TransportMode.Ferry;
    }

    public static bool IsShared(this TransportMode mode)
    {
        return mode is TransportMode.BikeShare or TransportMode.ScooterShare
            or TransportMode.Carpool or TransportMode.RideShare;
    }

    /// <summary>
    /// Émission de CO2 en g/km
    /// </summary>
    public static double GetCarbonEmissionPerKm(this TransportMode mode)
    {
        return mode switch
        {
            TransportMode.Walk => 0,
            TransportMode.Bike => 0,
            TransportMode.EBike => 5,
            TransportMode.Scooter => 10,
            TransportMode.ScooterShare => 10,
            TransportMode.BikeShare => 0,
            TransportMode.Bus => 68,
            TransportMode.Tram => 32,
            TransportMode.Metro => 14,
            TransportMode.Train => 41,
            TransportMode.RegionalTrain => 41,
            TransportMode.HighSpeedTrain => 14,
            TransportMode.Ferry => 115,
            TransportMode.Car => 192,
            TransportMode.Carpool => 96, // Car / 2
            TransportMode.Taxi => 192,
            TransportMode.RideShare => 96,
            _ => 0
        };
    }

    /// <summary>
    /// Calories brûlées par heure
    /// </summary>
    public static double GetCaloriesPerHour(this TransportMode mode)
    {
        return mode switch
        {
            TransportMode.Walk => 280,
            TransportMode.Bike => 450,
            TransportMode.EBike => 250,
            TransportMode.Scooter => 150,
            _ => 0
        };
    }
}
