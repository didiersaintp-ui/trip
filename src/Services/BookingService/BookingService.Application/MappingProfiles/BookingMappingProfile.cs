using AutoMapper;
using BookingService.Application.DTOs;
using BookingService.Domain.Entities;
using Newtonsoft.Json;

namespace BookingService.Application.MappingProfiles;

public class BookingMappingProfile : Profile
{
    public BookingMappingProfile()
    {
        CreateMap<Booking, BookingDto>()
            .ForMember(dest => dest.Passengers, opt => opt.MapFrom(src => src.Passengers))
            .ForMember(dest => dest.Tickets, opt => opt.MapFrom(src => src.Tickets))
            .ForMember(dest => dest.RouteDetails, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.RouteDetailsJson) ? null : JsonConvert.DeserializeObject(src.RouteDetailsJson)));

        CreateMap<Passenger, PassengerDto>();

        CreateMap<Ticket, TicketDto>()
            .ForMember(dest => dest.QrCodeValue, opt => opt.MapFrom(src => src.QrCode.Value))
            .ForMember(dest => dest.IsValid, opt => opt.MapFrom(src => src.IsValid()))
            .ForMember(dest => dest.QrCodeImage, opt => opt.Ignore())
            .ForMember(dest => dest.AppleWalletPassUrl, opt => opt.Ignore())
            .ForMember(dest => dest.GoogleWalletPassUrl, opt => opt.Ignore());

        CreateMap<CreatePassengerDto, Passenger>()
            .ConstructUsing(src => new Passenger(
                src.FirstName,
                src.LastName,
                src.Email,
                src.DateOfBirth,
                src.Type,
                src.PhoneNumber,
                src.DiscountCardNumber));
    }
}
