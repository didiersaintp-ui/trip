namespace BookingService.Domain.ValueObjects;

/// <summary>
/// Value object representing a QR code for ticket validation
/// </summary>
public class QrCode
{
    public string Value { get; private set; }
    public DateTime GeneratedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    private QrCode(string value, DateTime generatedAt, DateTime expiresAt)
    {
        Value = value;
        GeneratedAt = generatedAt;
        ExpiresAt = expiresAt;
    }

    public static QrCode Create(string bookingId, DateTime travelDate)
    {
        // QR code format: BOOKING-{BookingId}-{Timestamp}-{Hash}
        var timestamp = DateTime.UtcNow.Ticks;
        var hash = GenerateHash($"{bookingId}{timestamp}");
        var value = $"BOOKING-{bookingId}-{timestamp}-{hash}";

        return new QrCode(
            value,
            DateTime.UtcNow,
            travelDate.AddDays(1) // QR code expires 1 day after travel date
        );
    }

    public bool IsValid()
    {
        return DateTime.UtcNow <= ExpiresAt;
    }

    private static string GenerateHash(string input)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash).Substring(0, 8);
    }

    public override bool Equals(object? obj)
    {
        if (obj is not QrCode other) return false;
        return Value == other.Value;
    }

    public override int GetHashCode()
    {
        return Value.GetHashCode();
    }
}
