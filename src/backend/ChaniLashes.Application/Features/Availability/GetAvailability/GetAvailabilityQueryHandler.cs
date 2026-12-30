using ChaniLashes.Application.Common.Booking;
using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Time;
using ChaniLashes.Domain.Enums;
using ChaniLashes.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ChaniLashes.Application.Features.Availability.GetAvailability;

public sealed class GetAvailabilityQueryHandler(
    IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : IRequestHandler<GetAvailabilityQuery, IReadOnlyList<AvailabilitySlotDto>>
{
    public async Task<IReadOnlyList<AvailabilitySlotDto>> Handle(
        GetAvailabilityQuery request,
        CancellationToken cancellationToken)
    {
        var service = await dbContext.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId && s.IsActive, cancellationToken);

        if (service is null)
            throw new NotFoundException("Usluga nije pronađena.", "service_not_found");

        var availabilityWindows = await dbContext.AvailabilityWindows
            .AsNoTracking()
            .Where(window => window.Date == request.Date)
            .OrderBy(window => window.StartTime)
            .ToListAsync(cancellationToken);

        if (availabilityWindows.Count == 0)
            return [];

        var dayStartUtc = SalonTimeZone.ToUtc(request.Date, availabilityWindows[0].StartTime);
        var dayEndUtc = SalonTimeZone.ToUtc(request.Date, availabilityWindows[^1].EndTime);

        var timeOffIntervals = await dbContext.TimeOffExceptions
            .AsNoTracking()
            .Where(t => t.StartAtUtc < dayEndUtc && t.EndAtUtc > dayStartUtc)
            .Select(t => new { t.StartAtUtc, t.EndAtUtc })
            .ToListAsync(cancellationToken);

        var appointmentIntervals = await dbContext.Appointments
            .AsNoTracking()
            .Where(a =>
                a.Status == AppointmentStatus.Confirmed &&
                a.StartAtUtc < dayEndUtc &&
                a.EndAtUtc > dayStartUtc)
            .Select(a => new { a.StartAtUtc, a.EndAtUtc })
            .ToListAsync(cancellationToken);

        var blockedIntervals = new List<TimeInterval>(timeOffIntervals.Count + appointmentIntervals.Count);
        blockedIntervals.AddRange(timeOffIntervals.Select(t => new TimeInterval(t.StartAtUtc, t.EndAtUtc)));
        blockedIntervals.AddRange(appointmentIntervals.Select(a => new TimeInterval(a.StartAtUtc, a.EndAtUtc)));

        var slots = SlotCalculator.CalculateAvailableSlotsWithinAvailabilityWindows(
            localDate: request.Date,
            availabilityWindows: availabilityWindows,
            durationMinutes: service.DurationMinutes,
            bufferMinutes: service.BufferMinutes,
            blockedIntervals: blockedIntervals,
            nowUtc: timeProvider.GetUtcNow(),
            step: BookingRules.SlotStep,
            minLeadTime: BookingRules.MinLeadTime);

        return slots
            .Select(s => new AvailabilitySlotDto(
                StartAtUtc: s.StartAtUtc,
                EndAtUtc: s.EndAtUtc,
                LocalStartTime: s.LocalStartTime,
                LocalEndTime: s.LocalEndTime))
            .ToList();
    }
}
