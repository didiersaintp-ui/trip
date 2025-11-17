using BookingService.Domain.ValueObjects;

namespace BookingService.Domain.Entities;

/// <summary>
/// Represents a digital ticket with QR code
/// </summary>
public class Ticket
{
    public Guid Id { get; private set; }
    public Guid BookingId { get; private set; }
    public Guid PassengerId { get; private set; }
    public string TicketNumber { get; private set; }
    public QrCode QrCode { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public DateTime ValidFrom { get; private set; }
    public DateTime ValidUntil { get; private set; }
    public bool IsActivated { get; private set; }
    public DateTime? ActivatedAt { get; private set; }
    public string? AppleWalletPassId { get; private set; }
    public string? GoogleWalletPassId { get; private set; }

    // Navigation properties
    public Booking Booking { get; private set; } = null!;
    public Passenger Passenger { get; private set; } = null!;

    private Ticket() { } // EF Core

    public Ticket(
        Guid bookingId,
        Guid passengerId,
        DateTime validFrom,
        DateTime validUntil)
    {
        Id = Guid.NewGuid();
        BookingId = bookingId;
        PassengerId = passengerId;
        TicketNumber = GenerateTicketNumber();
        QrCode = QrCode.Create(bookingId.ToString(), validFrom);
        IssuedAt = DateTime.UtcNow;
        ValidFrom = validFrom;
        ValidUntil = validUntil;
        IsActivated = false;
    }

    public void Activate()
    {
        if (IsActivated)
            throw new InvalidOperationException("Ticket is already activated");

        if (DateTime.UtcNow < ValidFrom)
            throw new InvalidOperationException("Ticket is not yet valid");

        if (DateTime.UtcNow > ValidUntil)
            throw new InvalidOperationException("Ticket has expired");

        IsActivated = true;
        ActivatedAt = DateTime.UtcNow;
    }

    public void SetAppleWalletPass(string passId)
    {
        AppleWalletPassId = passId;
    }

    public void SetGoogleWalletPass(string passId)
    {
        GoogleWalletPassId = passId;
    }

    public bool IsValid()
    {
        var now = DateTime.UtcNow;
        return now >= ValidFrom && now <= ValidUntil && QrCode.IsValid();
    }

    private string GenerateTicketNumber()
    {
        // Format: TKT-YYYYMMDD-XXXXX (e.g., TKT-20231215-AB12C)
        var date = DateTime.UtcNow.ToString("yyyyMMdd");
        var random = Guid.NewGuid().ToString("N").Substring(0, 5).ToUpper();
        return $"TKT-{date}-{random}";
    }
}
