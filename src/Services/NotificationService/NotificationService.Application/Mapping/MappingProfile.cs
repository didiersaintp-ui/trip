using AutoMapper;
using NotificationService.Application.DTOs;
using NotificationService.Domain.Entities;
using System.Text.Json;

namespace NotificationService.Application.Mapping;

/// <summary>
/// Profil AutoMapper pour les mappings
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Notification mappings
        CreateMap<Notification, NotificationDto>()
            .ForMember(dest => dest.Type, opt => opt.MapFrom(src => src.Type.ToString()))
            .ForMember(dest => dest.Priority, opt => opt.MapFrom(src => src.Priority.ToString()))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()))
            .ForMember(dest => dest.Data, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.Data) ? null : JsonSerializer.Deserialize<Dictionary<string, object>>(src.Data)));

        // Device mappings
        CreateMap<Device, DeviceDto>()
            .ForMember(dest => dest.Platform, opt => opt.MapFrom(src => src.Platform.ToString()));

        CreateMap<DevicePreferences, DevicePreferencesDto>().ReverseMap();

        // Subscription mappings
        CreateMap<Subscription, SubscriptionDto>()
            .ForMember(dest => dest.Type, opt => opt.MapFrom(src => src.Type.ToString()));

        CreateMap<SubscriptionFilters, SubscriptionFiltersDto>().ReverseMap();
    }
}
