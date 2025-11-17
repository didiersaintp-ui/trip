using AutoMapper;
using RoutingService.Application.DTOs;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Application.Profiles;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Location mappings
        CreateMap<LocationDto, Location>()
            .ReverseMap();

        // Optimization weights mappings
        CreateMap<OptimizationWeightsDto, OptimizationWeights>()
            .ReverseMap();

        // Itinerary mappings
        CreateMap<Itinerary, ItineraryDto>()
            .ForMember(dest => dest.Profile, opt => opt.MapFrom(src => src.Profile.ToString()));

        CreateMap<ItineraryMetrics, ItineraryMetricsDto>();
        CreateMap<CriteriaScores, CriteriaScoresDto>();

        // Leg mappings
        CreateMap<Leg, LegDto>()
            .ForMember(dest => dest.Mode, opt => opt.MapFrom(src => src.Mode.ToString()));

        CreateMap<LegMetrics, LegMetricsDto>();
        CreateMap<TransitInfo, TransitInfoDto>();

        // Step mappings
        CreateMap<Step, StepDto>();
    }
}
