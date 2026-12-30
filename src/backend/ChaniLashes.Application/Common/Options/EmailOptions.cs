namespace ChaniLashes.Application.Common.Options;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string SmtpHost { get; init; } = "localhost";
    public int SmtpPort { get; init; } = 1025;
    public bool UseSsl { get; init; } = false;
    public string? SmtpUsername { get; init; }
    public string? SmtpPassword { get; init; }

    public string FromEmail { get; init; } = string.Empty;
    public string FromName { get; init; } = "Studio";
    public string AdminEmail { get; init; } = string.Empty;
    public string FrontendBaseUrl { get; init; } = "http://localhost:5173";

    public string SalonName { get; init; } = "Studio";
    public string SalonLocation { get; init; } = string.Empty;
    public string InstagramHandle { get; init; } = string.Empty;
    public string CalendarProductId { get; init; } = "Booking Platform";
    public string CalendarUidDomain { get; init; } = "booking.local";
}
