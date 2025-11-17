using AutoMapper;
using GeocodingService.Application.DTOs;
using GeocodingService.Domain.Entities;
using GeocodingService.Domain.ValueObjects;

namespace GeocodingService.Application.Profiles;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Coordinates mapping
        CreateMap<Coordinates, CoordinatesDto>()
            .ReverseMap();

        // Address mapping
        CreateMap<Address, AddressDto>()
            .ForMember(dest => dest.Coordinates, opt => opt.MapFrom(src => Coordinates.FromPoint(src.Location)))
            .ForMember(dest => dest.BoundingBox, opt => opt.MapFrom(src => MapBoundingBox(src.BoundingBox)));

        // Place mapping
        CreateMap<Place, PlaceDto>()
            .ForMember(dest => dest.Coordinates, opt => opt.MapFrom(src => Coordinates.FromPoint(src.Location)))
            .ForMember(dest => dest.BoundingBox, opt => opt.MapFrom(src => MapBoundingBox(src.BoundingBox)));
    }

    private BoundingBoxDto? MapBoundingBox(NetTopologySuite.Geometries.Polygon? polygon)
    {
        if (polygon == null) return null;

        var envelope = polygon.EnvelopeInternal;
        return new BoundingBoxDto
        {
            MinLongitude = envelope.MinX,
            MinLatitude = envelope.MinY,
            MaxLongitude = envelope.MaxX,
            MaxLatitude = envelope.MaxY
        };
    }
}
