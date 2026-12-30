using System.Globalization;
using ChaniLashes.Application.Common.Time;
using ChaniLashes.Domain.Entities;

namespace ChaniLashes.Application.Common.Booking;

public readonly record struct TimeInterval(DateTimeOffset StartUtc, DateTimeOffset EndUtc)
{
    /// <summary>
    /// Half-open interval overlap check: [StartUtc, EndUtc) overlaps [other.StartUtc, other.EndUtc).
    /// Intervals that exactly touch at a boundary do NOT overlap.
    /// </summary>
    public bool Overlaps(TimeInterval other) =>
        StartUtc < other.EndUtc && other.StartUtc < EndUtc;
}

public readonly record struct CalculatedSlot(
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    DateTimeOffset BlockedEndAtUtc,
    string LocalStartTime,
    string LocalEndTime);

public static class SlotCalculator
{
    public static IReadOnlyList<CalculatedSlot> CalculateAvailableSlotsWithinAvailabilityWindows(
        DateOnly localDate,
        IReadOnlyCollection<AvailabilityWindow> availabilityWindows,
        int durationMinutes,
        int bufferMinutes,
        IReadOnlyCollection<TimeInterval> blockedIntervals,
        DateTimeOffset nowUtc,
        TimeSpan? step = null,
        TimeSpan? minLeadTime = null)
    {
        var slots = availabilityWindows
            .Where(window => window.Date == localDate)
            .OrderBy(window => window.StartTime)
            .SelectMany(window => CalculateAvailableSlots(
                localDate,
                WorkingHours.Create(localDate.DayOfWeek, window.StartTime, window.EndTime),
                durationMinutes,
                bufferMinutes,
                blockedIntervals,
                nowUtc,
                step,
                minLeadTime))
            .GroupBy(slot => slot.StartAtUtc)
            .Select(group => group.First())
            .OrderBy(slot => slot.StartAtUtc)
            .ToList();

        return slots;
    }

    public static IReadOnlyList<CalculatedSlot> CalculateAvailableSlots(
        DateOnly localDate,
        WorkingHours? workingHours,
        int durationMinutes,
        int bufferMinutes,
        IReadOnlyCollection<TimeInterval> blockedIntervals,
        DateTimeOffset nowUtc,
        TimeSpan? step = null,
        TimeSpan? minLeadTime = null)
    {
        if (workingHours is null || workingHours.IsClosed)
            return [];

        if (durationMinutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(durationMinutes), "Duration must be positive.");

        if (bufferMinutes < 0)
            throw new ArgumentOutOfRangeException(nameof(bufferMinutes), "Buffer cannot be negative.");

        var effectiveStep = step ?? BookingRules.SlotStep;
        if (effectiveStep <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(step), "Step must be positive.");

        var effectiveLeadTime = minLeadTime ?? BookingRules.MinLeadTime;
        var earliestStartUtc = nowUtc.ToUniversalTime().Add(effectiveLeadTime);

        var dayStartUtc = SalonTimeZone.ToUtc(localDate, workingHours.StartTime);
        var dayEndUtc = SalonTimeZone.ToUtc(localDate, workingHours.EndTime);

        if (dayEndUtc <= dayStartUtc)
            return [];

        var totalBlockedMinutes = durationMinutes + bufferMinutes;
        var slots = new List<CalculatedSlot>();

        for (var candidateStartUtc = dayStartUtc; ; candidateStartUtc = candidateStartUtc.Add(effectiveStep))
        {
            var candidateBlockedEndUtc = candidateStartUtc.AddMinutes(totalBlockedMinutes);

            if (candidateBlockedEndUtc > dayEndUtc)
                break;

            if (candidateStartUtc < earliestStartUtc)
                continue;

            var candidateInterval = new TimeInterval(candidateStartUtc, candidateBlockedEndUtc);

            var isBlocked = false;
            foreach (var blocked in blockedIntervals)
            {
                if (candidateInterval.Overlaps(blocked))
                {
                    isBlocked = true;
                    break;
                }
            }

            if (isBlocked)
                continue;

            var candidateEndUtc = candidateStartUtc.AddMinutes(durationMinutes);
            var localStart = SalonTimeZone.ToBelgradeLocal(candidateStartUtc);
            var localEnd = SalonTimeZone.ToBelgradeLocal(candidateEndUtc);

            slots.Add(new CalculatedSlot(
                StartAtUtc: candidateStartUtc,
                EndAtUtc: candidateEndUtc,
                BlockedEndAtUtc: candidateBlockedEndUtc,
                LocalStartTime: localStart.ToString("HH:mm", CultureInfo.InvariantCulture),
                LocalEndTime: localEnd.ToString("HH:mm", CultureInfo.InvariantCulture)));
        }

        return slots;
    }

    public static bool IsWithinWorkingHours(
        WorkingHours? workingHours,
        DateTimeOffset startAtUtc,
        DateTimeOffset blockedEndAtUtc)
    {
        if (workingHours is null || workingHours.IsClosed)
            return false;

        var utcStart = startAtUtc.ToUniversalTime();
        var utcEnd = blockedEndAtUtc.ToUniversalTime();

        var localStart = SalonTimeZone.ToBelgradeLocal(utcStart);
        var localDate = DateOnly.FromDateTime(localStart.DateTime);

        if (localDate.DayOfWeek != workingHours.DayOfWeek)
            return false;

        var dayStartUtc = SalonTimeZone.ToUtc(localDate, workingHours.StartTime);
        var dayEndUtc = SalonTimeZone.ToUtc(localDate, workingHours.EndTime);

        return utcStart >= dayStartUtc && utcEnd <= dayEndUtc;
    }

    public static bool HasOverlap(
        TimeInterval candidate,
        IEnumerable<TimeInterval> existingIntervals)
    {
        foreach (var existing in existingIntervals)
        {
            if (candidate.Overlaps(existing))
                return true;
        }

        return false;
    }
}
