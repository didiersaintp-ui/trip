using AutoMapper;
using MediatR;
using NotificationService.Application.DTOs;
using NotificationService.Application.Queries;
using NotificationService.Domain.Repositories;

namespace NotificationService.Application.Handlers;

public class GetUserDevicesQueryHandler : IRequestHandler<GetUserDevicesQuery, List<DeviceDto>>
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly IMapper _mapper;

    public GetUserDevicesQueryHandler(
        IDeviceRepository deviceRepository,
        IMapper mapper)
    {
        _deviceRepository = deviceRepository;
        _mapper = mapper;
    }

    public async Task<List<DeviceDto>> Handle(GetUserDevicesQuery request, CancellationToken cancellationToken)
    {
        var devices = await _deviceRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        return _mapper.Map<List<DeviceDto>>(devices);
    }
}
