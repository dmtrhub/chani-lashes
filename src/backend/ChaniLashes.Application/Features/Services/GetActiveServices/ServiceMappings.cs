using ChaniLashes.Domain.Entities;

namespace ChaniLashes.Application.Features.Services.GetActiveServices;

public static class ServiceMappings
{
    public static ServiceDto ToDto(this Service service) =>
        new(
            Id: service.Id,
            Name: service.Name,
            Slug: service.Slug,
            Description: service.Description,
            DurationMinutes: service.DurationMinutes,
            BufferMinutes: service.BufferMinutes,
            PriceRsd: service.PriceRsd);
}
