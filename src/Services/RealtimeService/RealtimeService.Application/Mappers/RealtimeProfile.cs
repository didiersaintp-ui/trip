using AutoMapper;
using RealtimeService.Application.DTOs;
using RealtimeService.Domain.Entities;
using RealtimeService.Domain.ValueObjects;

namespace RealtimeService.Application.Mappers;

public class RealtimeProfile : Profile
{
    public RealtimeProfile()
    {
        // TripUpdate mappings
        CreateMap<TripUpdate, TripUpdateDto>();
        CreateMap<StopTimeUpdate, StopTimeUpdateDto>();
        CreateMap<StopTimeEvent, StopTimeEventDto>()
            .ForMember(dest => dest.DelayDescription,
                opt => opt.MapFrom(src => src.Delay.HasValue ? new Delay(src.Delay.Value).Description : null));

        // VehiclePosition mappings
        CreateMap<VehiclePosition, VehiclePositionDto>();
        CreateMap<Position, PositionDto>();

        // Alert mappings
        CreateMap<Alert, AlertDto>();
        CreateMap<TranslatedString, TranslatedStringDto>();
        CreateMap<TimeRange, TimeRangeDto>()
            .ForMember(dest => dest.StartDateTime,
                opt => opt.MapFrom(src => src.Start.HasValue ? DateTimeOffset.FromUnixTimeSeconds(src.Start.Value).DateTime : (DateTime?)null))
            .ForMember(dest => dest.EndDateTime,
                opt => opt.MapFrom(src => src.End.HasValue ? DateTimeOffset.FromUnixTimeSeconds(src.End.Value).DateTime : (DateTime?)null));
        CreateMap<EntitySelector, EntitySelectorDto>();

        // Reverse mappings (for updates/creates if needed)
        CreateMap<TripUpdateDto, TripUpdate>();
        CreateMap<StopTimeUpdateDto, StopTimeUpdate>();
        CreateMap<StopTimeEventDto, StopTimeEvent>();
        CreateMap<VehiclePositionDto, VehiclePosition>();
        CreateMap<PositionDto, Position>();
        CreateMap<AlertDto, Alert>();
        CreateMap<TranslatedStringDto, TranslatedString>();
        CreateMap<TimeRangeDto, TimeRange>();
        CreateMap<EntitySelectorDto, EntitySelector>();
    }
}
