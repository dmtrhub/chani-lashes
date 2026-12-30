using MediatR;

namespace ChaniLashes.Application.Features.Availability.GetAvailability;

public sealed record GetAvailabilityQuery(Guid ServiceId, DateOnly Date)
    : IRequest<IReadOnlyList<AvailabilitySlotDto>>;
