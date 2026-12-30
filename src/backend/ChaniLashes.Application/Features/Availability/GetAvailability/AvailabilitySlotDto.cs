namespace ChaniLashes.Application.Features.Availability.GetAvailability;

public sealed record AvailabilitySlotDto(
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    string LocalStartTime,
    string LocalEndTime);
