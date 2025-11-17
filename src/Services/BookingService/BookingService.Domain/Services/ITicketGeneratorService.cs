using BookingService.Domain.Entities;

namespace BookingService.Domain.Services;

/// <summary>
/// Service for generating tickets and QR codes
/// </summary>
public interface ITicketGeneratorService
{
    /// <summary>
    /// Generates a QR code image for a ticket
    /// </summary>
    byte[] GenerateQrCodeImage(Ticket ticket, int pixelsPerModule = 20);

    /// <summary>
    /// Generates a PDF ticket document
    /// </summary>
    Task<byte[]> GeneratePdfTicketAsync(Ticket ticket, Booking booking, Passenger passenger);

    /// <summary>
    /// Generates an Apple Wallet pass
    /// </summary>
    Task<byte[]> GenerateAppleWalletPassAsync(Ticket ticket, Booking booking, Passenger passenger);

    /// <summary>
    /// Generates a Google Wallet pass URL
    /// </summary>
    Task<string> GenerateGoogleWalletPassUrlAsync(Ticket ticket, Booking booking, Passenger passenger);
}
