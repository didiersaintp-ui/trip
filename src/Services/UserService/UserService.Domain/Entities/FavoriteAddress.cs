using System;

namespace UserService.Domain.Entities;

public class FavoriteAddress
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Label { get; private set; } // "Domicile", "Travail", "Personnalisé"
    public string Address { get; private set; }
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }
    public string? AdditionalInfo { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation property
    public virtual User User { get; private set; } = null!;

    private FavoriteAddress() { }

    public FavoriteAddress(
        Guid userId,
        string label,
        string address,
        double latitude,
        double longitude,
        string? additionalInfo = null)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Label = label;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
        AdditionalInfo = additionalInfo;
        CreatedAt = DateTime.UtcNow;
    }

    public void Update(
        string label,
        string address,
        double latitude,
        double longitude,
        string? additionalInfo = null)
    {
        Label = label;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
        AdditionalInfo = additionalInfo;
        UpdatedAt = DateTime.UtcNow;
    }
}
