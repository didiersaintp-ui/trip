namespace BookingService.Application.DTOs;

public class TicketDto
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid PassengerId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string QrCodeValue { get; set; } = string.Empty;
    public byte[]? QrCodeImage { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidUntil { get; set; }
    public bool IsActivated { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public bool IsValid { get; set; }
    public PassengerDto? Passenger { get; set; }
    public string? AppleWalletPassUrl { get; set; }
    public string? GoogleWalletPassUrl { get; set; }
}
