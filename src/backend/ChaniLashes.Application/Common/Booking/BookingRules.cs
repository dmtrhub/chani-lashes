namespace ChaniLashes.Application.Common.Booking;

public static class BookingRules
{
    public static readonly TimeSpan SlotStep = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan MinLeadTime = TimeSpan.FromMinutes(60);
}
