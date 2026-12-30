using ChaniLashes.Application.Common.Booking;
using ChaniLashes.Application.Common.Time;
using ChaniLashes.Domain.Entities;

namespace ChaniLashes.UnitTests.Booking;

public sealed class SlotCalculatorTests
{
    private static readonly DateOnly TestMonday = new(2027, 2, 1); // Winter (CET = UTC+1)
    private static readonly WorkingHours WeekdayHours =
        WorkingHours.Create(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(13, 0));

    [Fact]
    public void TimeInterval_Overlaps_DetectsOverlapAndAllowsExactBoundaryTouching()
    {
        var baseStart = new DateTimeOffset(2027, 2, 1, 9, 0, 0, TimeSpan.Zero); // 10:00 Belgrade

        // Existing: 10:00-10:30 treatment + 15m buffer => [10:00, 10:45)
        var existing = new TimeInterval(baseStart, baseStart.AddMinutes(45));

        // Candidate overlapping buffer: [10:30, 11:15)
        var overlapsBuffer = new TimeInterval(baseStart.AddMinutes(30), baseStart.AddMinutes(75));
        Assert.True(existing.Overlaps(overlapsBuffer));
        Assert.True(overlapsBuffer.Overlaps(existing));

        // Candidate touching end boundary exactly: [10:45, 11:30)
        var touchesAfter = new TimeInterval(baseStart.AddMinutes(45), baseStart.AddMinutes(90));
        Assert.False(existing.Overlaps(touchesAfter));
        Assert.False(touchesAfter.Overlaps(existing));

        // Candidate touching start boundary exactly: [09:15, 10:00)
        var touchesBefore = new TimeInterval(baseStart.AddMinutes(-45), baseStart);
        Assert.False(existing.Overlaps(touchesBefore));
        Assert.False(touchesBefore.Overlaps(existing));

        // Candidate completely inside existing
        var contained = new TimeInterval(baseStart.AddMinutes(5), baseStart.AddMinutes(20));
        Assert.True(existing.Overlaps(contained));
    }

    [Fact]
    public void CalculateAvailableSlots_BlocksOverlappingAppointmentIncludingBuffer_AndAllowsBufferBoundary()
    {
        var nowUtc = SalonTimeZone.ToUtc(TestMonday, new TimeOnly(6, 0));

        // Service: 30 min + 15 min buffer = 45 min total blocked interval
        // Existing appointment at 10:00 local => blocked [10:00, 10:45)
        var existingStart = SalonTimeZone.ToUtc(TestMonday, new TimeOnly(10, 0));
        var existingBlockedEnd = existingStart.AddMinutes(45);

        var slots = SlotCalculator.CalculateAvailableSlots(
            localDate: TestMonday,
            workingHours: WeekdayHours,
            durationMinutes: 30,
            bufferMinutes: 15,
            blockedIntervals: [new TimeInterval(existingStart, existingBlockedEnd)],
            nowUtc: nowUtc,
            step: TimeSpan.FromMinutes(15),
            minLeadTime: TimeSpan.FromMinutes(60));

        var localStartTimes = slots.Select(s => s.LocalStartTime).ToList();

        // 09:00 [09:00, 09:45) -> allowed
        // 09:15 [09:15, 10:00) -> touches 10:00 exactly -> allowed!
        // 09:30 [09:30, 10:15) -> overlaps -> blocked
        // 09:45 [09:45, 10:30) -> overlaps -> blocked
        // 10:00 [10:00, 10:45) -> overlaps -> blocked
        // 10:15 [10:15, 11:00) -> overlaps -> blocked
        // 10:30 [10:30, 11:15) -> overlaps -> blocked
        // 10:45 [10:45, 11:30) -> touches 10:45 exactly -> allowed!
        Assert.Contains("09:00", localStartTimes);
        Assert.Contains("09:15", localStartTimes);
        Assert.DoesNotContain("09:30", localStartTimes);
        Assert.DoesNotContain("09:45", localStartTimes);
        Assert.DoesNotContain("10:00", localStartTimes);
        Assert.DoesNotContain("10:15", localStartTimes);
        Assert.DoesNotContain("10:30", localStartTimes);
        Assert.Contains("10:45", localStartTimes);

        // Verify EndAtUtc is client-facing duration (30 min), not including buffer
        var nineSlot = slots.Single(s => s.LocalStartTime == "09:00");
        Assert.Equal("09:30", nineSlot.LocalEndTime);
        Assert.Equal(TimeSpan.FromMinutes(30), nineSlot.EndAtUtc - nineSlot.StartAtUtc);
        Assert.Equal(TimeSpan.FromMinutes(45), nineSlot.BlockedEndAtUtc - nineSlot.StartAtUtc);

        // Closing time is 13:00 -> last valid 45m blocked slot is 12:15 ([12:15, 13:00))
        Assert.Equal("12:15", localStartTimes[^1]);
    }

    [Fact]
    public void CalculateAvailableSlots_ReturnsEmpty_WhenDayIsClosedOrWorkingHoursNull()
    {
        var nowUtc = SalonTimeZone.ToUtc(TestMonday, new TimeOnly(6, 0));

        var closedResult = SlotCalculator.CalculateAvailableSlots(
            TestMonday,
            WorkingHours.Closed(DayOfWeek.Monday),
            30,
            15,
            [],
            nowUtc);

        var nullResult = SlotCalculator.CalculateAvailableSlots(
            TestMonday,
            null,
            30,
            15,
            [],
            nowUtc);

        Assert.Empty(closedResult);
        Assert.Empty(nullResult);
    }

    [Fact]
    public void CalculateAvailableSlots_UsesOnlyAvailabilityWindows_AndExcludesAppointmentsAndTimeOff()
    {
        var afternoonWindow = AvailabilityWindow.Create(TestMonday, new TimeOnly(13, 0), new TimeOnly(15, 0));
        var morningWindow = AvailabilityWindow.Create(TestMonday, new TimeOnly(9, 0), new TimeOnly(11, 0));
        var appointmentStart = SalonTimeZone.ToUtc(TestMonday, new TimeOnly(9, 30));
        var timeOffStart = SalonTimeZone.ToUtc(TestMonday, new TimeOnly(13, 30));
        var nowUtc = SalonTimeZone.ToUtc(TestMonday.AddDays(-1), new TimeOnly(9, 0));

        var slots = SlotCalculator.CalculateAvailableSlotsWithinAvailabilityWindows(
            TestMonday,
            [afternoonWindow, morningWindow],
            durationMinutes: 30,
            bufferMinutes: 15,
            blockedIntervals:
            [
                new TimeInterval(appointmentStart, appointmentStart.AddMinutes(45)),
                new TimeInterval(timeOffStart, timeOffStart.AddMinutes(30))
            ],
            nowUtc: nowUtc,
            minLeadTime: TimeSpan.Zero);

        Assert.Equal(["10:15", "14:00", "14:15"], slots.Select(slot => slot.LocalStartTime));
    }

    [Fact]
    public void CalculateAvailableSlots_ReturnsEmpty_WhenNoAvailabilityWindowsExistForDate()
    {
        var slots = SlotCalculator.CalculateAvailableSlotsWithinAvailabilityWindows(
            TestMonday,
            [],
            durationMinutes: 30,
            bufferMinutes: 15,
            blockedIntervals: [],
            nowUtc: SalonTimeZone.ToUtc(TestMonday.AddDays(-1), new TimeOnly(9, 0)),
            minLeadTime: TimeSpan.Zero);

        Assert.Empty(slots);
    }

    [Fact]
    public void CalculateAvailableSlots_ExcludesTimeOffExceptionInterval()
    {
        var nowUtc = SalonTimeZone.ToUtc(TestMonday, new TimeOnly(6, 0));

        // Time off blocks 10:00 - 12:00 local
        var timeOff = TimeOffException.Create(
            SalonTimeZone.ToUtc(TestMonday, new TimeOnly(10, 0)),
            SalonTimeZone.ToUtc(TestMonday, new TimeOnly(12, 0)),
            "Privatne obaveze");

        var slots = SlotCalculator.CalculateAvailableSlots(
            TestMonday,
            WeekdayHours,
            durationMinutes: 30,
            bufferMinutes: 15,
            blockedIntervals: [new TimeInterval(timeOff.StartAtUtc, timeOff.EndAtUtc)],
            nowUtc: nowUtc);

        var localStartTimes = slots.Select(s => s.LocalStartTime).ToList();

        Assert.Equal(["09:00", "09:15", "12:00", "12:15"], localStartTimes);
    }

    [Fact]
    public void CalculateAvailableSlots_SkipsPastSlotsAndRespectsLeadTime()
    {
        // Now is 10:10 local -> earliest allowed start (with 60m lead time) is 11:10 local
        var nowUtc = SalonTimeZone.ToUtc(TestMonday, new TimeOnly(10, 10));

        var slots = SlotCalculator.CalculateAvailableSlots(
            TestMonday,
            WeekdayHours,
            durationMinutes: 30,
            bufferMinutes: 15,
            blockedIntervals: [],
            nowUtc: nowUtc,
            step: TimeSpan.FromMinutes(15),
            minLeadTime: TimeSpan.FromMinutes(60));

        Assert.NotEmpty(slots);
        Assert.Equal("11:15", slots[0].LocalStartTime);
        Assert.DoesNotContain(slots, s => s.LocalStartTime == "11:00");
    }

    [Fact]
    public void CalculateAvailableSlots_HandlesBelgradeDstTransitionsWithoutInvalidOrDuplicateSlots()
    {
        // Spring forward in Europe/Belgrade: 2027-03-28 (02:00 -> 03:00)
        var springForwardDate = new DateOnly(2027, 3, 28);
        var overnightHours = WorkingHours.Create(DayOfWeek.Sunday, new TimeOnly(1, 0), new TimeOnly(4, 0));
        var beforeSpring = new DateTimeOffset(2027, 3, 27, 12, 0, 0, TimeSpan.Zero);

        var springSlots = SlotCalculator.CalculateAvailableSlots(
            springForwardDate,
            overnightHours,
            durationMinutes: 30,
            bufferMinutes: 0,
            blockedIntervals: [],
            nowUtc: beforeSpring,
            step: TimeSpan.FromMinutes(30),
            minLeadTime: TimeSpan.Zero);

        // 01:00-04:00 across spring-forward is only 2 real hours (01:00, 01:30, 03:00, 03:30)
        Assert.Equal(["01:00", "01:30", "03:00", "03:30"], springSlots.Select(s => s.LocalStartTime));
        Assert.Equal(springSlots.Count, springSlots.Select(s => s.StartAtUtc).Distinct().Count());

        // Fall back in Europe/Belgrade: 2026-10-25 (03:00 -> 02:00)
        var fallBackDate = new DateOnly(2026, 10, 25);
        var fallHours = WorkingHours.Create(DayOfWeek.Sunday, new TimeOnly(9, 0), new TimeOnly(11, 0));
        var beforeFall = new DateTimeOffset(2026, 10, 24, 12, 0, 0, TimeSpan.Zero);

        var fallSlots = SlotCalculator.CalculateAvailableSlots(
            fallBackDate,
            fallHours,
            durationMinutes: 30,
            bufferMinutes: 0,
            blockedIntervals: [],
            nowUtc: beforeFall,
            step: TimeSpan.FromMinutes(30),
            minLeadTime: TimeSpan.Zero);

        // After fall-back, 09:00 local is CET (UTC+1) => 08:00Z
        Assert.Equal(new DateTimeOffset(2026, 10, 25, 8, 0, 0, TimeSpan.Zero), fallSlots[0].StartAtUtc);
        Assert.Equal("09:00", fallSlots[0].LocalStartTime);
    }

    [Fact]
    public void IsWithinWorkingHours_ValidatesDayAndBufferEnd()
    {
        var start = SalonTimeZone.ToUtc(TestMonday, new TimeOnly(12, 15));
        var validEnd = start.AddMinutes(45); // 13:00 local
        var lateEnd = start.AddMinutes(60); // 13:15 local

        Assert.True(SlotCalculator.IsWithinWorkingHours(WeekdayHours, start, validEnd));
        Assert.False(SlotCalculator.IsWithinWorkingHours(WeekdayHours, start, lateEnd));
        Assert.False(SlotCalculator.IsWithinWorkingHours(WorkingHours.Closed(DayOfWeek.Monday), start, validEnd));
        Assert.False(SlotCalculator.IsWithinWorkingHours(
            WorkingHours.Create(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(20, 0)),
            start,
            validEnd));
    }
}
