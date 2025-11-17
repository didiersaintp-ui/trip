using GeocodingService.Application.DTOs;
using MediatR;

namespace GeocodingService.Application.Queries;

public class ReverseGeocodeQuery : IRequest<AddressDto?>
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}
