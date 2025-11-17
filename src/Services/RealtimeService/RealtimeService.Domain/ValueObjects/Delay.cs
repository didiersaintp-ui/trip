namespace RealtimeService.Domain.ValueObjects;

/// <summary>
/// Value object representing a delay in transit service
/// </summary>
public record Delay
{
    /// <summary>
    /// Delay in seconds (positive = late, negative = early, 0 = on time)
    /// </summary>
    public int Seconds { get; init; }

    /// <summary>
    /// Creates a new Delay instance
    /// </summary>
    /// <param name="seconds">Delay in seconds</param>
    public Delay(int seconds)
    {
        Seconds = seconds;
    }

    /// <summary>
    /// Gets the delay in minutes (rounded)
    /// </summary>
    public int Minutes => (int)Math.Round(Seconds / 60.0);

    /// <summary>
    /// Gets the delay in minutes (with decimal)
    /// </summary>
    public double MinutesDecimal => Seconds / 60.0;

    /// <summary>
    /// Indicates if the service is late
    /// </summary>
    public bool IsLate => Seconds > 0;

    /// <summary>
    /// Indicates if the service is early
    /// </summary>
    public bool IsEarly => Seconds < 0;

    /// <summary>
    /// Indicates if the service is on time (within 1 minute tolerance)
    /// </summary>
    public bool IsOnTime => Math.Abs(Seconds) <= 60;

    /// <summary>
    /// Gets the delay status as a string
    /// </summary>
    public string Status
    {
        get
        {
            if (IsOnTime) return "ON_TIME";
            if (IsLate) return "LATE";
            return "EARLY";
        }
    }

    /// <summary>
    /// Gets a human-readable description of the delay
    /// </summary>
    public string Description
    {
        get
        {
            if (IsOnTime) return "On time";

            var minutes = Math.Abs(Minutes);
            var status = IsLate ? "late" : "early";

            if (minutes == 0) return $"{Math.Abs(Seconds)}s {status}";
            if (minutes == 1) return $"1 minute {status}";
            return $"{minutes} minutes {status}";
        }
    }

    /// <summary>
    /// Creates a Delay from minutes
    /// </summary>
    public static Delay FromMinutes(int minutes) => new(minutes * 60);

    /// <summary>
    /// Creates a Delay representing on-time service
    /// </summary>
    public static Delay OnTime => new(0);

    /// <summary>
    /// Adds two delays together
    /// </summary>
    public static Delay operator +(Delay a, Delay b) => new(a.Seconds + b.Seconds);

    /// <summary>
    /// Subtracts one delay from another
    /// </summary>
    public static Delay operator -(Delay a, Delay b) => new(a.Seconds - b.Seconds);

    public override string ToString() => Description;
}
