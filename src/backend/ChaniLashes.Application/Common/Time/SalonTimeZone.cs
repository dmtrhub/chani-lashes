namespace ChaniLashes.Application.Common.Time;

public static class SalonTimeZone
{
    public const string IanaId = "Europe/Belgrade";
    public const string WindowsId = "Central European Standard Time";

    public static TimeZoneInfo Belgrade { get; } = ResolveBelgradeTimeZone();

    public static DateTimeOffset ToBelgradeLocal(DateTimeOffset utcInstant)
    {
        var utc = utcInstant.ToUniversalTime();
        return TimeZoneInfo.ConvertTime(utc, Belgrade);
    }

    public static DateTimeOffset ToUtc(DateOnly localDate, TimeOnly localTime)
    {
        var localDateTime = localDate.ToDateTime(localTime, DateTimeKind.Unspecified);
        var offset = Belgrade.GetUtcOffset(localDateTime);
        return new DateTimeOffset(localDateTime, offset).ToUniversalTime();
    }

    private static TimeZoneInfo ResolveBelgradeTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(IanaId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(WindowsId);
        }
    }
}
