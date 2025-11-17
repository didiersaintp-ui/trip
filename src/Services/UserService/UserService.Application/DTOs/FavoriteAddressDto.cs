using System;

namespace UserService.Application.DTOs;

public record FavoriteAddressDto(
    Guid Id,
    string Label,
    string Address,
    double Latitude,
    double Longitude,
    string? AdditionalInfo);
